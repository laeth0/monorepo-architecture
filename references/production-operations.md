# Production and deployment conventions

Apply the sections relevant to the project's deployment and operating model. Use the SaaS examples when the project needs tenant isolation or server-managed sessions.

## Runtime configuration and PostgreSQL

- Follow [Options Interface Selection](backend.md#options-interface-selection) when configuring long-lived services and hosted workers.
- Run PostgreSQL with a predictable major version in Docker Compose and the integration suite. Keep the database on the internal network, use a named volume for local durability, and inject connection credentials through configuration. Put local setup and the supported commands in `backend/README.md`. Publish a multi-stage .NET container that runs as a non-root user, and align its SDK and ASP.NET runtime images with the selected framework.
- Keep EF migrations and their snapshots in Infrastructure. Preserve any custom SQL for provider features or triggers in a migration when it is absent from the EF model snapshot. Keep design-time commands pointed at the Infrastructure project and Presentation startup project.
- Apply production migrations through a controlled runner with an authorized database role before routing traffic, and stage schema changes for old and new replicas when rolling deployments require it.
- Keep seeding in the standalone console under `backend/tools/Seeder`. Add demo and administrative seed routines when the project needs them. Run the tool explicitly against a migrated database. Use stable fixture IDs, preserve existing data on repeat runs, and obtain seed credentials through configuration.

**Why.** Separate migration, seeding, and process startup responsibilities let each environment control database changes safely.

### Standalone seeder shape

The console takes one explicit argument, such as `--seed <target>`, so nothing is seeded by accident.

- Each routine implements an `ISeeder` interface with a `Name`, its `Dependencies`, and whether `all` includes it. The runner orders them and rejects unknown names and cycles.
- One run uses one transaction and a transaction-scoped advisory lock, so two runs cannot interleave, and reports inserted and skipped counts.
- It registers only Infrastructure persistence and what the routines need, and links `appsettings*.json` from Presentation so both read the same defaults.
- Exit codes separate success, usage or configuration errors, database failures, and cancellation. Messages name the setting to fix and never print secrets.

### Containers and the local stack

- Build the API in stages: restore from the project files first so the layer is cached, publish, then copy into the ASP.NET runtime image and run as `$APP_UID`. The start command names the assembly set by `AssemblyName`.
- Exclude tests, local environment files, build output, and stored uploads in `.dockerignore`.
- The [bundled Compose file](../assets/repository-root/compose.yaml) is for local development. It publishes ports on `127.0.0.1` only, keeps PostgreSQL unpublished, requires secrets with `${NAME:?message}`, passes the database password as `PGPASSWORD` instead of in the connection string, and waits for health checks before starting dependents.
- The local stack serves HTTPS with a self-signed certificate in the ignored `.local/https/` folder, with `localhost` and the API's service name as subject alternative names. Only the public certificate is mounted into the client container. Set `AllowedHosts` to include that service name.

Create the certificate once, from the repository root:

```sh
mkdir -p .local/https
openssl req -x509 -newkey rsa:3072 -sha256 -nodes -days 365 \
  -subj '/CN=localhost' \
  -addext 'subjectAltName=DNS:localhost,DNS:backend,IP:127.0.0.1' \
  -addext 'extendedKeyUsage=serverAuth' \
  -out .local/https/backend.crt -keyout .local/https/backend.key
```

On Linux, also make the key readable by the container's non-root user. In Git Bash on Windows, prefix the `openssl` command with `MSYS_NO_PATHCONV=1`, or the shell rewrites `/CN=localhost` into a file path and the command fails.

### Apply migrations at host startup

Copy [DatabaseMigrationHostedService.cs](../assets/database-migrations/DatabaseMigrationHostedService.cs) to `backend/src/Infrastructure/Persistence` and [DatabaseMigrationOptions.cs](../assets/database-migrations/DatabaseMigrationOptions.cs) to `backend/src/Infrastructure/Options`. The bundled service uses a neutral example advisory-lock key. Keep the configured key stable across replicas and application versions. For an existing deployment, preserve the key already used by its migration runners.

Register the service before hosted workers that use the migrated schema. In `Infrastructure/ServiceCollection/BackgroundServiceRegistrationExtensions.cs`, bind the options and supply the same configured connection string that Infrastructure uses for `AppDbContext`.

```csharp
services.AddOptions<DatabaseMigrationOptions>()
    .BindConfiguration(DatabaseMigrationOptions.SectionName)
    .Configure(options => options.ConnectionString = connectionString)
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.ConnectionString),
        "Automatic migrations require the database connection string.")
    .Validate(options => options.MaxConnectionAttempts > 0,
        "MaxConnectionAttempts must be positive.")
    .Validate(options => options.ConnectionRetryDelay > TimeSpan.Zero &&
                         options.ConnectionRetryDelay.TotalMilliseconds <= int.MaxValue,
        "ConnectionRetryDelay must be positive and supported by Task.Delay.")
    .ValidateOnStart();
services.AddHostedService<DatabaseMigrationHostedService>();
```

Keep `DatabaseMigrations:Enabled` disabled in base settings and enable it in `appsettings.Development.json`. The hosted service checks the flag, opens a scope for `AppDbContext`, and skips work when there are no migrations in the assembly. It acquires a PostgreSQL advisory lock on a separate, unpooled connection and holds that connection open while `MigrateAsync` applies pending migrations. Connection retries are bounded and limited to transient failures. Required migration failures propagate and stop startup.

**Why.** Keeping the lock on its own connection lets the service hold it while EF opens its own connections. Each instance waits its turn before touching the schema.

### Generate and verify migrations from the command line

Use a `dotnet-ef` version that matches the EF Core major version. Pin it in a local tool manifest if the new project standardizes its CLI tools. From `backend/`, use Infrastructure as the target and Presentation as the startup project. `Persistence/Migrations` is relative to Infrastructure. [Microsoft EF Core CLI reference](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)

```powershell
dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Presentation --output-dir Persistence/Migrations
dotnet ef migrations has-pending-model-changes --project src/Infrastructure --startup-project src/Presentation
dotnet ef database update --project src/Infrastructure --startup-project src/Presentation -- --environment Development
```

Use `InitialCreate` for the first migration and a name that describes the change for subsequent migrations. Run `database update` against the configured development database you intend to modify. Keep database verification in the PostgreSQL integration suite as well.

## Production quality notes

### Scalability

- Keep the API stateless across replicas. Store durable and cross-instance state in the owning shared store. Keep process-local state disposable and avoid shared mutable state and single-instance assumptions.
- Bound page size, batch size, queue depth, and concurrency where workload can grow. Paginate with a stable, unique ordering. Consider keyset pagination for large sequential listings and process large datasets incrementally. Define how the system slows or rejects incoming work at capacity.
- Budget PostgreSQL connections across all replicas, worker processes, and pools. Account for other database clients and PostgreSQL capacity. Keep EF Core contexts and transactions short-lived and avoid concurrent use of one `DbContext`.
- Use representative load measurements to decide whether to increase resources per instance, add replicas, or address a shared bottleneck. Consider independently scaling background workers when long-running work or its resource demand diverges from HTTP traffic.
- Consider distributed caching when multiple replicas need shared cache state and the expected benefit justifies it. Follow the consistency and invalidation rules under [Performance](#performance).

### Performance

- Use asynchronous database and network I/O. Avoid sync-over-async and wrapping I/O in `Task.Run`. Dispose owned resources promptly and avoid buffering large results in memory.
- Project EF Core reads to required fields and use no-tracking queries when entities will not be updated. Inspect generated SQL and query counts on hot paths to catch N+1 queries, excessive joins, and avoidable round trips.
- Review PostgreSQL execution plans for expensive queries. Choose indexes from actual filter, join, and sort patterns, accounting for their write cost. Consider bounded batches or set-based operations when per-row processing becomes costly, while preserving transaction and concurrency semantics.
- Serialize explicit response DTOs and bound response sizes. Preserve the public contract when reducing payloads. Consider streaming only where the contract and resource lifetime support it.
- Cache only when measured benefit justifies it. Define ownership, expiration, invalidation after successful writes, acceptable staleness, and tenant or authorization scope. Account for concurrent cache misses when they can overload the source.
- Profile significant changes under representative data and concurrency. Compare latency, throughput, and resource use against a baseline before tuning or claiming improvement.

### Security

- Review relevant risks for new or changed endpoints using the [OWASP Top 10](https://owasp.org/projects/Top-Ten/) and [OWASP API Security Top 10](https://api-security.owasp.org/).
- For JWT bearer authentication, validate the signature, allowed signing algorithms, issuer, audience, and lifetime. Keep tokens out of URLs and diagnostics. Apply server-side authorization policies and check access to each resource identified by client input to prevent broken object-level authorization. Scope reads and writes by tenant where applicable.
- Validate the shape, size, and allowed values of incoming data. Map request DTOs to an explicit set of writable fields to prevent overposting. Use parameterized queries for values and allowlist any dynamic SQL identifiers.
- Use least-privilege database and service accounts and deployment-provided secrets. Require HTTPS in deployed environments and apply encryption at rest according to approved data protection requirements. Return safe errors without leaking internal details.
- Restrict CORS to the browser origins, methods, and headers the API needs. Review applicable HTTP security headers at the host or proxy boundary, including HSTS for production HTTPS and cache controls for sensitive responses.
- Apply request-size limits and proportionate rate limits to abuse-prone or expensive endpoints. Check direct and transitive NuGet dependencies for known vulnerabilities when changing packages.

### Availability

- When adding deployment probes, keep liveness focused on the process and use readiness for dependencies that are essential to serving traffic. Monitor optional dependencies separately so their failure does not remove healthy replicas.
- For deployment or restart changes, verify that instances can stop accepting traffic and drain in-flight requests within the shutdown window. Design background work to stop safely or resume with the rules under [Resilience and Fault Tolerance](#resilience-and-fault-tolerance).
- For rolling deployments, keep schema changes compatible with old and new replicas. Stage breaking changes, assess lock and backfill costs, and coordinate migration execution through a single deployment step or another controlled runner.
- When reviewing a production topology, identify single points of failure. Consider redundancy or failover based on established requirements. For backup or recovery changes, verify PostgreSQL restores and record the procedure, duration, and recoverable data point.
- Use defined service level indicators (SLIs) to measure service level objectives (SLOs) and any applicable service level agreements (SLAs). Use the project's recovery time objective (RTO) and recovery point objective (RPO) to evaluate restore evidence. Report undefined targets as unspecified.

### Resilience and Fault Tolerance

- Set finite dependency timeouts within the caller's overall deadline and propagate cancellation. Retry only transient failures when replay is safe, with bounded attempts, exponential backoff, and jitter. Coordinate retry policies across layers to prevent amplification.
- Consider a circuit breaker for repeated dependency failures and bulkhead isolation when one workload can exhaust resources needed by another. When applying either pattern, define recovery behavior and the response under saturation.
- Make retryable writes and jobs idempotent when duplicate execution is possible. Enforce uniqueness or concurrency rules at the database boundary where applicable. After an uncertain commit or external outcome, reconcile against durable state before replaying an operation that may have succeeded.
- Use transactions for changes that must commit together. For partial failures across independent systems, define reconciliation or compensation where supported. Degrade optional features only when the fallback preserves authorization and data integrity, and return a clear failure for required work.
- When background work must survive restarts, persist job state or checkpoints and resume safely. Bound worker concurrency and repeated failures so stalled jobs cannot exhaust shared resources.

## Authentication and tenant-aware access

Follow the [login and security guide](login-security.md) when implementing tokens, browser authentication, or production traffic defenses.

- Configure a deny-by-default authorization policy and explicitly mark public endpoints. Determine access to resources from the authenticated caller and current permissions. Configure known proxies when using forwarded headers.
- For a server-managed SaaS session model, share session and rate-limit state across replicas. Decide how to rotate refresh credentials, revoke them with session changes, and handle a missing refresh response before implementing the flow. Use a consistent lock order for authentication writes, such as tenant, user, session, then refresh-token rows when those records exist. Adapt the lock scope, token transport, and session model to the project.
- Apply tenant-aware limits to expensive operations, pages, storage, and workers when one tenant could exhaust shared capacity. Coordinate limits with durable or shared state where they must apply across replicas. Review resource consumption and latency by tenant where practical, while keeping metric dimensions bounded.

**Why.** Access rules and limits need to hold for every request, including a request served by another replica or a tenant generating a heavy workload.

## Private file storage

Keep storage behind an Application interface such as `IFileStorage` and implement the provider in Infrastructure. For private uploads, bound and validate the content, authorize access to stored files, and keep object keys independent of the provider. For example, stage files before a short metadata transaction, recheck quota under the tenant lock, and use durable cleanup records for files whose metadata is removed. Reconcile ambiguous commits before compensating or replaying.

**Why.** Explicit ownership and retry rules help the project survive failures without losing records, exposing files, or running the same operation twice.

## Observability and verification

- Use structured logs and propagate trace identifiers across requests, database work, and background dependencies where supported. Keep diagnostics free of credentials and unnecessary personal data. Measure response latency, throughput, errors, and relevant database pools, queries, and dependency failures. Use bounded metric labels and existing .NET instrumentation.
- Review the affected scalability, performance, security, availability, resilience, and diagnostic signals before completion. Report observations with the environment and scenario. Use only agreed service and recovery targets, and claim results only when backed by measurements or a relevant verification.

**Why.** Operational checks show what the service can handle and which failures an operator can diagnose and recover from.

# Backend Guidelines

These instructions apply under `backend/`. Use the supported .NET target selected for the project. Replace `ProjectName` in commands and configuration keys with the project's solution or connection-string name as appropriate.

The PostgreSQL, EF Core, and DBML rules below apply to the relational backend profile. If the project uses MongoDB or another data store, use its own persistence configuration, schema documentation, and integration tests while preserving the layer boundaries.

## Clean Architecture with Vertical Slice Architecture

Use **Clean Architecture** for layer boundaries and dependency direction. Use **Vertical Slice Architecture** within the Application layer to organize each use case by feature and operation.

Use data-only entities and keep business behavior in Application. Do not introduce domain-driven design (DDD), value objects, aggregates, or aggregate roots in the backend.

Represent every application-managed database table, including operational tables, with an entity in `src/Domain/Entities` under the `Domain.Entities` namespace and a matching table in `projectSchema.dbml`.

Do not implement soft deletion. Account deactivation is represented by `IsActive`.

Do not add entity audit fields or audit trails. Use timestamps only where they serve a business or operational function.

Add `User.Version` only when a feature requires it. Use `Guid` for its type.

- **Domain** (`src/Domain`) owns entity data and shared domain types. It has no project dependencies. Define entities as data-only classes with public `{ get; set; }` properties. Keep constructors with behavior and business methods out of entities.
- **Application** (`src/Application`) owns business behavior, use cases, and the interfaces they need for external operations. It references Domain.
- **Infrastructure** (`src/Infrastructure`) implements Application interfaces for persistence and external services. It references Application.
- **Presentation** (`src/Presentation`) hosts the API and owns HTTP contracts, controllers, and startup. Controllers delegate use cases to Application. Wire Infrastructure implementations in `Program.cs`.
- Define HTTP API routes with controllers in `src/Presentation/Controllers`. Every API controller inherits from the shared `ApiController` base.
- Organize Application as `Features/<Feature>/<UseCase>`. Controllers invoke use cases directly. Keep each operation's input validator and operation-specific contracts in its slice.
- Use the shared Scrutor scan in Application, Infrastructure, and Presentation for services with a lifetime marker. Use `IScopedService` for Application use cases so controllers can inject them directly. Keep framework registration methods, hosted services, and explicit instance and factory registrations in the owning layer.

## Build and run

From `backend/`, build the solution with `dotnet build ProjectName.slnx` and start the API with `dotnet run --project src/Presentation --launch-profile https`. Find the Development OpenAPI document at `/openapi/v1.json` on the API's configured HTTPS origin.

Run the integration tests from `backend/` with `dotnet test --solution ProjectName.slnx`. They need Docker. To run one layer, use `dotnet test --project tests/<Layer>.IntegrationTests`.

Preserve existing routes and response contracts unless the task changes them.

## Configuration and Options Pattern

- Use the ASP.NET Core Options Pattern for structured backend configuration. Bind each section to a dedicated, strongly typed class with a descriptive `Options` suffix, such as `JwtOptions`, `SessionOptions`, `DatabaseMigrationOptions`, or `TokenCleanupOptions`. Define each section name in one place. Reserve options classes for actual configuration.
- Centralize binding and registration in startup or the owning layer's dependency injection extensions. Keep infrastructure-specific options in Infrastructure and HTTP-specific options in Presentation. Use cases, business services, repositories, and other components consume typed options whenever possible. Keep direct `IConfiguration` access at the configuration boundary.
- Validate critical options using Data Annotations or `IValidateOptions<T>` as appropriate. Use `ValidateOnStart()` to detect missing or invalid settings before the application starts accepting requests.
- Configure environment-specific settings, URLs, timeouts, token lifetimes, retry limits, and background job intervals through configuration. Store non-sensitive values in `appsettings.json` and environment-specific configuration files. Supply secrets through .NET User Secrets, environment variables, or a deployment secret store. Preserve Docker and Linux compatibility and keep sensitive values out of logs and error responses.

### Options Interface Selection

- Use `IOptions<T>` when values can stay fixed for the lifetime of the running application.
- Use `IOptionsSnapshot<T>` in scoped services that need updated values between requests or scopes.
- Use `IOptionsMonitor<T>` when singleton services, hosted services, or other components need to observe configuration reloads. Read `CurrentValue` when starting an operation that needs the latest settings.
- Match options access to the consumer's lifetime. A singleton or hosted service that needs scoped options must resolve them within an explicit scope for that operation.

## PostgreSQL

Run `docker compose up --build` from the repository root to start the full stack. Compose stores database files in the `postgres-data` volume and keeps PostgreSQL on the internal network. Use the root `.env.example` template to configure an ignored `.env` with a PostgreSQL password before first startup.

For a backend running outside Compose, configure `ConnectionStrings:ProjectName` in .NET User Secrets or set `ConnectionStrings__ProjectName` to the connection string for a reachable PostgreSQL instance.

## Database Migrations and Schema Documentation

CRITICAL RULE: Every database model or relationship change must include the corresponding `backend/projectSchema.dbml` update and a newly generated EF Core migration in the same task. Keep the EF Core model, migrations, and documented schema synchronized.

Whenever a database model or relationship is added, modified, or removed in a way that affects the persisted schema:

1. Update the corresponding domain entities or persistence models.
2. Update EF Core entity configurations.
3. Update `backend/projectSchema.dbml`.
4. Generate a new EF Core migration.
5. Review the generated migration and model snapshot.
6. Verify that the migration represents the intended schema changes.
7. Build the affected projects and verify model consistency.

## 3. C# Coding Conventions

- Follow established C# and .NET naming and formatting conventions.
- Use `sealed` for classes that are not designed for inheritance when appropriate.
- Follow the existing project conventions for namespaces and file organization.

## C# Constructors

For non-record classes and structs, use traditional, explicitly declared constructors. Do not use primary constructors.

**Incorrect**
```csharp
public class UserService(IUserRepository userRepository)
{
    // Implementation
}
```

**Correct**
```csharp
public class UserService
{
    private readonly IUserRepository _userRepository;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    // Implementation
}
```

Apply this convention when generating or refactoring non-record C# types.

Records are exempt. Use positional syntax for simple data records and explicit constructors when a record needs custom initialization or validation.

## Dates and Timestamps

- Use UTC for persisted timestamps unless a documented business requirement specifies another representation.
- Do not mix UTC and local time in persistence or business logic.
- Inject `TimeProvider` for time-dependent business behavior.
- Avoid direct calls to `DateTime.Now`, `DateTime.UtcNow`, or equivalent static time APIs inside business logic.
- Use `DateOnly` for calendar dates that do not represent an instant in time.
- Use appropriate timestamp types for events that represent specific instants.
- Preserve the existing PostgreSQL timestamp mapping conventions.
- Perform timezone conversions at appropriate application boundaries.
- Consider daylight-saving changes and date-boundary conditions when relevant.

## 20. Testability and Integration Testing Policy

This section overrides the root automated-test guidance for backend tasks. Backend automated tests are integration tests that exercise the business logic against real infrastructure.

### Scope and Obligation

- Write integration tests for all backend business logic: use-case behavior and validation, lifecycle and state transitions, authorization and tenant isolation where applicable, concurrency and idempotency, persistence constraints, background processing, and the HTTP contract (status codes, Problem Details, and messages in the supported languages).
- Every new or changed business rule, use case, or bug fix needs integration tests in the same task. A bug fix needs a regression test that fails without the fix.
- Aim for the highest practical coverage of business behavior, not of lines. Enumerate the scenarios for each feature before writing tests: success, invalid input, boundaries, permissions, tenant isolation, duplicate and concurrent requests, partial failures, and time-dependent behavior. Ask the user about unclear scenarios under the root clarification rules, and record the confirmed scenarios in the feature's specification under `docs/requirement/`.
- Tests encode the documented behavior in `docs/requirement/`. When the code and the specification disagree, ask the user. Do not change either side, and never weaken or delete a test to make an implementation pass.
- Do not add unit, functional, or end-to-end test projects unless the user requests them.

### Project and Structure

- Tests live under `backend/tests`, listed in `ProjectName.slnx` under a `/tests/` folder, in one test project per Clean Architecture layer plus one shared support library:
  - `Application.IntegrationTests` covers use cases and business rules under `Features/<Feature>/<UseCase>/`.
  - `Infrastructure.IntegrationTests` covers persistence, constraints, locking, background workers, and file storage, mirroring `src/Infrastructure`.
  - `Presentation.IntegrationTests` covers the HTTP contract: authentication, authorization policies, tenant isolation through the API where applicable, Problem Details, and localization.
  - `IntegrationTests.Support` is a class library, not a test project. It holds the shared test host, PostgreSQL fixture, builders, and helpers so no layer repeats them. Put code in it only when more than one test project needs it.
  Test projects use xUnit v3 and share their settings and packages through `backend/tests/Directory.Build.props`. The support library adds Shouldly, Testcontainers for PostgreSQL, `Microsoft.AspNetCore.Mvc.Testing`, and `FakeTimeProvider`. Keep test package versions in line with the selected .NET target. Each test project declares the PostgreSQL fixture as an assembly fixture, so each assembly starts its own container.
- Mirror the production structure inside each project so a reader can find the tests for any code. Application tests resolve the real use cases from dependency injection and assert results and persisted state. Place a test in the project of the layer that owns the behavior it verifies. Keep the support library free of assertions about business behavior.
- Name a test class after the use case or component it covers, such as `CreateCustomerUseCaseTests`. Name each test after the behavior and scenario, such as `Confirm_WhenPropertyIsAlreadyReserved_ReturnsConflict`.

### Real Dependencies and Isolation

- Use a real PostgreSQL database in Docker through Testcontainers, with the same major version as `compose.yaml`. Do not use in-memory or SQLite providers, because they do not enforce PostgreSQL behavior such as `citext`, check constraints, composite keys, and locks.
- Start one container per test assembly run. Create the schema by applying the real EF Core migrations once into a template database, and give each test class its own database cloned from it. Classes run in parallel and tests inside a class run sequentially. A migration that cannot be applied must fail the run.
- Run the application through `WebApplicationFactory` with test configuration, a `FakeTimeProvider`, and a controllable current user, so a test can call a use case as a given user or call the API through HTTP. Keep production code free of test-only branches. Use only throwaway generated secrets and never real credentials.
- Each test creates its own Companies, users, and data through builders. Tests must not depend on execution order, shared mutable state, wall-clock time, sleeps, or the contents of another test's database.

### Clean Test Code

- Follow Arrange, Act, Assert and test one behavior per test. Use `[Theory]` for boundary values and equivalent cases.
- Assert observable outcomes: returned results and errors, persisted state, and HTTP responses. Do not assert implementation details such as private calls or query shapes.
- Keep logic out of tests. Move repeated setup into builders and helpers with intention-revealing names. Name meaningful values with constants instead of unexplained literals.
- Pass cancellation tokens, dispose scopes and clients, and keep each test fast and deterministic.
- Drive background workers by advancing the `FakeTimeProvider` instead of waiting.

### Testability of Production Code

- Design production code so it can be tested through its public contracts: explicit dependencies, focused responsibilities, `TimeProvider` for time, and replaceable external integrations.
- When code is hard to test, make the smallest behavior-preserving change that adds a seam, such as exposing the entry point to the test host or injecting a dependency. Do not change business behavior to make a test easier. Report such changes.
- Prefer public contracts over `InternalsVisibleTo`. Use it only when a public seam would distort the design. The only current use is the Presentation project exposing its internal top-level `Program` to `IntegrationTests.Support`, so `WebApplicationFactory<Program>` can host the real application without a test-only `partial class Program`.

### Running and Reporting

- Run the suite from `backend/` with Docker available: `dotnet test --solution ProjectName.slnx`. Run it, together with the solution build, before reporting backend work as complete.
- Report the scenarios covered, the scenarios deliberately left uncovered, and any test that could not be run. Measure business-logic coverage with the standard .NET coverage collector when asked, and report it. Do not claim a coverage target the user has not defined.

## Testability and Code Quality

- **Design for Testability.** Write modular, loosely coupled code that is easy to test, maintain, and extend.
- **Dependency Injection.** Depend on abstractions rather than concrete implementations. Use constructor injection to enable mocking and substitution.
- **Separation of Concerns.** Keep business logic independent of infrastructure, databases, external APIs, and frameworks.
- **Testable Business Logic.** Ensure business logic can be tested through its public contracts with explicit dependencies, so integration tests can exercise it without test-only code.
- **Integration Testing.** Write integration tests for business logic, database operations, API endpoints, authentication, and interactions between components under the [Testability and Integration Testing Policy](#20-testability-and-integration-testing-policy).
- **Deterministic Tests.** Avoid hidden dependencies, shared mutable state, and direct reliance on system time, randomness, or external services.
- **Edge Cases.** Cover success scenarios, validation failures, authorization failures, boundary conditions, and unexpected errors.
- **Test-Friendly Design.** Prefer small, focused methods, explicit dependencies, and predictable behavior. Avoid static state and unnecessary side effects.
- **Regression Prevention.** Verify behavior changes and bug fixes with relevant checks. Add or update integration tests under the Testability and Integration Testing Policy.
- **Code Quality.** Follow SOLID principles and Clean Architecture without introducing unnecessary abstractions or complexity.

## API Client Compatibility

The backend API must be designed as a client-agnostic HTTP API. The frontend may be a mobile application (Flutter/iOS/Android), a web application, or any other client type — the backend must serve all of them equally well without assumptions about the consuming client.

- Never couple API design to a specific client type. Do not embed mobile-only, web-only, or platform-specific behavior in the API layer.
- Return clean, well-structured JSON responses with consistent field naming, status codes, and error shapes regardless of which client calls the endpoint.
- Use standard HTTP conventions: correct status codes (200, 201, 400, 401, 403, 404, 422, 500), Content-Type: application/json, and RESTful resource naming.
- Design endpoints around domain resources and operations, not around the UI needs of a single client.
- Avoid baking pagination style, response shape, or field selection that only fits one client's view model; keep responses general and let clients consume what they need.
- Support authorized browser origins through the CORS policy in [Security](#security).
- Authentication (JWT bearer) must work for all client types — mobile apps, web browsers, and any future client — without client-specific auth flows in the API itself.

## Production Quality Attributes

Apply these rules to the parts of the backend affected by the change. Evaluate patterns marked “consider” against a concrete requirement or observed bottleneck. Keep HTTP controls in Presentation, persistence and dependency policies in Infrastructure, and business decisions in Application or Domain. Preserve correctness, authorization, and data consistency when tuning.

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

### Observability

- Use structured logs for outcomes and failures. Propagate correlation or trace identifiers across HTTP requests, database calls, external dependencies, and background work where supported. Keep credentials, tokens, and unnecessary personal data out of logs and trace attributes.
- Measure request latency at p50, p95, and p99 alongside throughput and error rates. Track relevant CPU, memory, thread pool, and database connection-pool utilization, plus query latency and dependency latency, timeouts, and failures.
- Keep metric dimensions bounded. When adding telemetry, use existing ASP.NET Core and .NET instrumentation conventions and keep it compatible with OpenTelemetry where applicable.
- When operational monitoring is in scope, tie alerts to user impact, defined objectives, or actionable saturation signals. Identify the owner and the first diagnostic step.

## Multi-Tenant Resource Isolation — Noisy Neighbor Problem

For multi-tenant SaaS projects, consider the Noisy Neighbor Problem when designing, implementing, or modifying features.

Ensure that excessive resource consumption by one Company does not significantly degrade the performance, availability, or reliability of other Companies.

- Apply Company-aware rate limiting and resource quotas where appropriate.
- Use pagination and enforce bounded query results.
- Optimize database queries and maintain appropriate indexes.
- Avoid expensive, unbounded queries, long-running transactions, and unnecessary database locks.
- Limit concurrent resource-intensive operations.
- Process heavy operations asynchronously using bounded background workloads where appropriate.
- Prevent one Company from monopolizing database connections, CPU, memory, storage, or background processing capacity.
- Consider fairness when processing jobs across multiple Companies.
- Monitor resource consumption, latency, and failures at the Company level where practical.
- Ensure resource isolation mechanisms remain effective across multiple application instances.

Evaluate the impact of every resource-intensive feature on other Companies.

Prefer simple, measurable, and scalable mitigation strategies. Do not introduce unnecessary infrastructure or complexity without demonstrated need.

## Backend Implementation Validation

Review each item that applies to the change and report verification gaps. The [Testability and Integration Testing Policy](#20-testability-and-integration-testing-policy) governs automated tests. Run them and report the result.

- **Scalability.** Check replica assumptions, workload bounds, and shared dependency capacity.
- **Performance.** Inspect query behavior and response sizes on affected paths. Use representative measurements for performance-sensitive changes.
- **Security.** Check identity, resource access, input validation, data exposure, and any changed dependencies or configuration.
- **Availability.** Check probe behavior, shutdown, migration compatibility, and restore evidence when affected.
- **Resilience.** Check timeout and retry interactions, partial failures, duplicate execution, and recovery.
- **Observability.** Verify the affected signals can help diagnose failures and omit sensitive data.
- Claim performance, scalability, availability, or recovery targets only when they are defined and supported by relevant measurements or operational verification. Record the environment, workload or scenario, and any limitations.

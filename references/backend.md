# Start a new ASP.NET Core backend

Use these conventions when scaffolding or changing the backend of the monorepo. Start from the [monorepo layout](../SKILL.md) and use the confirmed requirements for the API and data model.

The persistence examples in this reference use PostgreSQL and EF Core. For a project that explicitly selects MongoDB, keep the shared scaffolding and layer boundaries while choosing persistence configuration, schema documentation, and integration tests appropriate to MongoDB.

When presenting a plan or explaining the setup, pair each step with a short reason tied to the project. Explain which problem the step solves, especially when proposing a folder, dependency, or shared implementation. Use the bundled source files for the prescribed implementations. Use the requested project's name in solution names and project-specific settings. Adapt the examples, feature names, and business rules to the target project.

For requirements, API conventions, and implementation review, read [the engineering workflow](engineering-workflow.md). When building or changing behavior, follow [the integration testing guide](integration-testing.md). For database startup and deployment, read [the production operations guide](production-operations.md). Use its [production quality notes](production-operations.md#production-quality-notes) when reviewing scalability, performance, security, availability, and resilience. When writing a use case, controller, query, or worker, read [application patterns](application-patterns.md).

## Contents

- [Framework version](#framework-version)
- [Shared architecture and provider-specific practices](#shared-architecture-and-provider-specific-practices)
- [Clarify the project before scaffolding](#clarify-the-project-before-scaffolding)
- [Scaffold the backend directory](#scaffold-the-backend-directory)
- [Apply Clean Architecture to project boundaries](#apply-clean-architecture-to-project-boundaries)
- [C# Constructors](#c-constructors) and [Dates and Timestamps](#dates-and-timestamps)
- [Assembly references and dependency injection](#assembly-references-and-dependency-injection)
- [Provide current request identity through ICurrentUser](#provide-current-request-identity-through-icurrentuser), including [login and token renewal](#secure-login-and-token-renewal)
- [Keep the database schema synchronized](#keep-the-database-schema-synchronized)
- [Keep Infrastructure options in one folder](#keep-infrastructure-options-in-one-folder)
- [Run PostgreSQL](#run-postgresql)
- [Organize Application into vertical slices](#organize-application-into-vertical-slices)
- [Handle request exceptions in global middleware](#handle-request-exceptions-in-global-middleware)
- [Configure the Presentation request pipeline](#configure-the-presentation-request-pipeline)
- [Put shared Application code in Common](#put-shared-application-code-in-common)
- [Verify behavior before completion](#verify-behavior-before-completion)

## Framework version

For each new backend, check [Microsoft's .NET downloads](https://dotnet.microsoft.com/en-us/download/dotnet) and use the latest stable, supported ASP.NET Core release with its matching .NET target framework and stable SDK. Keep the SDK, target framework, and deployment runtime aligned. If a hosting or dependency constraint blocks that release, explain the constraint and ask the user to resolve it before choosing a different version.

**Why.** A supported release receives servicing updates. Aligning build and deployment versions reduces compatibility surprises.

## Shared architecture and provider-specific practices

Apply the left column with any database. The right column is what PostgreSQL and EF Core add; replace it with the selected provider's equivalent.

| Shared architecture | PostgreSQL and EF Core specific |
| --- | --- |
| Four layers and their references, vertical slices, data-only entities | `IAppDbContext` with `DbSet<TEntity>` properties and the EF `Database` facade |
| Use cases, validators, `Result`, shared API controller, global middleware | `IEntityTypeConfiguration<TEntity>` mappings, migrations, the startup migration service |
| Dependency registration, lifetime markers, typed options, `TimeProvider` | `projectSchema.dbml` kept in step with the EF model, `citext`, PostgreSQL enum mapping |
| Current-user contract, access checks, tenant scoping | `FOR UPDATE`, `FOR SHARE`, `SKIP LOCKED`, advisory locks, `SqlState` error codes |
| Atomic writes, versioned updates, idempotent retries | Testcontainers PostgreSQL with template databases, connection budgets, `AsNoTracking` |

**Why.** A project on another database still gets the same boundaries, without copying mechanisms its provider does not have.

## Clarify the project before scaffolding

Read the project brief, repository instructions, and any existing requirements. Confirm the first workflows, actors and permissions, expected API behavior, data and persistence needs, and deployment constraints. Ask only about unresolved decisions that affect the design or expected behavior. Record the agreed scope and acceptance criteria before implementation.

Maintain approved behavior in `docs/requirement/` using the regular engineering workflow. Confirm the new project's tenancy, retention rules, supported languages, and identity model before applying SaaS or localization examples.

**Why.** Confirming decisions early gives the first slices observable acceptance criteria and prevents guessed business rules from shaping the API or schema.

## Scaffold the backend directory

Create `src`, `tests`, and `tools` directly under `backend/`. Use the requested project name for `ProjectName.slnx` and keep the folder and layer project names shown here.

```text
backend/
├── src/
│   ├── Application/Application.csproj
│   ├── Domain/Domain.csproj
│   ├── Infrastructure/Infrastructure.csproj
│   └── Presentation/Presentation.csproj
├── tests/
│   ├── Application.IntegrationTests/
│   ├── Infrastructure.IntegrationTests/
│   ├── Presentation.IntegrationTests/
│   ├── IntegrationTests.Support/
│   └── Directory.Build.props
├── tools/
│   └── Seeder/
│       ├── Seeders/
│       ├── Program.cs
│       ├── README.md
│       ├── Seeder.csproj
│       ├── SeederOptions.cs
│       ├── SeederRunner.cs
│       └── SystemAdminSeedOptions.cs  (when the project seeds an administrator)
├── .dockerignore
├── .gitignore
├── AGENTS.md
├── CLAUDE.md
├── Dockerfile
├── global.json
├── ProjectName.slnx
├── projectSchema.dbml
└── README.md
```

| Path | Purpose |
| --- | --- |
| `src/`, `tests/`, `tools/` | Keep runtime code, integration tests, and separately invoked tools in distinct directories. Mirror them as `/src/`, `/tests/`, and `/tools/` in the solution. |
| `tools/Seeder/` | Run data seeding as a standalone console against a migrated database. Keep individual seed routines in `Seeders/`, orchestration in `SeederRunner.cs`, and settings in typed options. Document how to run the tool in its README. |
| `.gitignore` | Always include it. Ignore `bin/`, `obj/`, `TestResults/`, IDE state, and local environment files. Keep a safe `.env.example` tracked when the project uses environment files. |
| `AGENTS.md` and `CLAUDE.md` | Copy the bundled [AGENTS.md](../assets/backend/AGENTS.md) and [CLAUDE.md](../assets/backend/CLAUDE.md) into `backend/`. The `@AGENTS.md` import lets both agents read the same backend rules. |
| `Dockerfile` and `.dockerignore` | Always include the backend container build and exclude local files and generated output from its build context. |
| `global.json` | Always include it in `backend/` to select the Microsoft Testing Platform runner for the integration suite. |
| `projectSchema.dbml` and `README.md` | Keep the database schema diagram alongside the solution and document local build, run, test, migration, and seeding commands in the backend README. |

**Why.** This layout gives agents and developers predictable entry points for source, tests, tooling, and local setup. Running the seeder separately keeps data initialization out of API startup.

Copy these bundled files into `backend/` and replace `ProjectName`:

| Template | Destination |
| --- | --- |
| [Dockerfile](../assets/backend/Dockerfile) | `backend/Dockerfile` |
| [dockerignore.template](../assets/backend/dockerignore.template) | `backend/.dockerignore` |
| [gitignore.template](../assets/backend/gitignore.template) | `backend/.gitignore` |
| [global.json](../assets/backend/global.json) | `backend/global.json` |

### Set these project file properties

| Project | Setting | Why |
| --- | --- | --- |
| All four layers | `TargetFramework`, `Nullable` and `ImplicitUsings` enabled | Consistent compiler behavior. |
| `Presentation` | `<AssemblyName>ProjectName</AssemblyName>` | The project file stays `Presentation.csproj` while the published assembly is `ProjectName.dll`, which the Dockerfile starts. |
| `Presentation` | `UserSecretsId` (run `dotnet user-secrets init`) | Local secrets stay outside the repository. |
| `Presentation` | `<InternalsVisibleTo Include="IntegrationTests.Support" />` | The test host can start the internal `Program` without test-only production code. |
| `Infrastructure` | `<FrameworkReference Include="Microsoft.AspNetCore.App" />` | Hosted services, configuration binding, and password hashing come from the shared framework. |

Name test projects and their namespaces after the layer, without the project name.

After the first restore, run `dotnet list package --vulnerable --include-transitive`. A package can bring in a vulnerable version of another, for example through the JWT packages. Pin the patched version with a direct reference in the owning layer, comment it with the advisory ID and the condition for removing it, and restore again.

## Apply Clean Architecture to project boundaries

> But note that I should want you to create the four layers like these layers exactly in here.

Use the exact four layer paths and capitalization shown in the tree. Use only the layer name as the `.csproj` filename stem. Keep nullable reference types and implicit usings enabled consistently.

| Project | Responsibility | Project references |
| --- | --- | --- |
| `backend/src/Domain` | Data-only entities, enums, domain constants, and other project-specific domain types | None |
| `backend/src/Application` | Business rules, use cases, validation, and interfaces for external operations | `Domain` |
| `backend/src/Infrastructure` | Implement Application interfaces for persistence and external services | `Application` |
| `backend/src/Presentation` | ASP.NET Core controllers, HTTP contracts, and dependency wiring at startup | `Application`, `Infrastructure` |

**Why.** The project references keep HTTP, database provider configuration, and external-service implementations outside Application. Matching project filenames to layer names makes those boundaries recognizable across backends.

### Use the standard backend stack

Use stable package versions compatible with the selected .NET target and with each other. Keep EF Core runtime and design packages on the same version and select an Npgsql provider that supports that EF Core release.

| Layer | Technology or NuGet package | Why it belongs there |
| --- | --- | --- |
| Application | `FluentValidation` and `FluentValidation.DependencyInjectionExtensions` | Define request validators beside their use cases or shared feature contracts and discover them during Application registration. |
| Application and Infrastructure | `Microsoft.EntityFrameworkCore`, with `Microsoft.EntityFrameworkCore.Relational` in Application | Application uses EF Core query and relational operations through `IAppDbContext`. Infrastructure owns the context implementation, entity mappings, provider setup, and migrations. |
| Application | `Scrutor` | The layer owns the shared assembly scan that registers services by their lifetime markers. |
| Infrastructure | PostgreSQL and `Npgsql.EntityFrameworkCore.PostgreSQL` | PostgreSQL stores application data. The Npgsql EF Core provider connects the Infrastructure context to PostgreSQL. |
| Presentation | `Microsoft.AspNetCore.Authentication.JwtBearer` | Validates incoming JWT bearer credentials at the HTTP boundary. |
| Presentation | `Microsoft.EntityFrameworkCore.Design` with `PrivateAssets` set to `all` | Gives the Presentation startup project EF Core design-time tooling for the migrations owned by Infrastructure. |
| Presentation | `Microsoft.AspNetCore.OpenApi` and `Scalar.AspNetCore` | ASP.NET Core produces the OpenAPI document, and Scalar renders it as an interactive API reference. For a new backend, map the Scalar endpoint alongside the OpenAPI document in Development. |

### Domain contents and project naming

> And note that in the domain layer, I put the entities, enums, constants, and the domain thing that is for the project.
>
> Name the project file `Domain.csproj` using only the layer name.
>
> I don't want to mention the project name in the .csproj.

Place data-only entities in `Domain/Entities` and domain enums in `Domain/Enums`. Keep domain constants and any other project-specific domain types in `Domain`.

Use public `{ get; set; }` properties for entities and place business behavior in Application. Keep DDD aggregates, aggregate roots, and value objects out of this data-only model. Seal classes where inheritance has no purpose.

Use physical deletion when business rules permit it and `IsActive` for account deactivation. Add persisted timestamps only for a business or operational purpose, and introduce audit fields, audit trails, or soft deletion only when the project explicitly requires them. If a feature requires `User.Version`, use `Guid`.

**Why.** This gives data entities and domain vocabulary a common home while Application owns the behavior that uses them.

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

**Why.** Explicit constructors make dependency assignment and initialization easy to find.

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

**Why.** Consistent time representations preserve calendar dates and instants across time zones. An injected clock lets tests cover expiry and date boundaries deterministically.

## Assembly references and dependency injection

Create `AssemblyReference.cs` in both `backend/src/Application` and `backend/src/Infrastructure`. Import `System.Reflection`, use the owning layer's namespace (`Application` or `Infrastructure`), and use this class in both files.

```csharp
public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
```

`AssemblyReference.Assembly` identifies the compiled assembly that contains the marker class. It gives assembly scans a type-safe reference to the owning layer. Application uses it to discover validators and services with lifetime markers. Infrastructure uses it to discover services with lifetime markers and EF Core entity configurations.

Create `DependencyInjection.cs` alongside `AssemblyReference.cs` in each layer.

- **Application** exposes `AddApplication(this IServiceCollection services)` on `ApplicationServices`. Register Application validators, including internal validators, and services with lifetime markers by scanning `AssemblyReference.Assembly`.
- **Infrastructure** exposes `AddInfrastructure(this IServiceCollection services, IConfiguration configuration)` on `InfrastructureServices`. Delegate registrations to the owning Infrastructure extensions for persistence, authentication, background workers, and external integrations as required by the project.
- **Presentation** calls `AddApplication()` and `AddInfrastructure(builder.Configuration)` on `builder.Services` from `Program.cs` before building the host.

**Why.** Each layer owns its service registrations, so startup can compose the backend by calling one entry point per layer.

### Split registration code by responsibility

Create `backend/src/Application/ServiceCollection` and `backend/src/Infrastructure/ServiceCollection` for service registration extensions. When a registration group in `DependencyInjection.cs` grows long or handles several services for one concern, move its implementation into a focused extension in the owning layer's `ServiceCollection` folder. Keep `AddApplication()` and `AddInfrastructure()` as short entry points that call those extensions. Simple registrations can stay in the entry point.

| Layer | Registration example |
| --- | --- |
| Application | `DependencyInjection.cs` registers validators directly. `ServiceCollection/MarkedServiceRegistration.cs` owns the shared Scrutor scan and lifetime rules. |
| Infrastructure | `DependencyInjection.cs` calls focused extensions in `ServiceCollection`, such as `PersistenceRegistrationExtensions.cs`, `AuthenticationRegistrationExtensions.cs`, `BackgroundServiceRegistrationExtensions.cs`, and `CompanyContractRegistrationExtensions.cs`. Each file owns the registrations for its concern. |

**Why.** The entry points show which groups the layer registers, while each extension keeps the details of one concern together. A change to persistence wiring, for example, can be reviewed in the persistence registration file.

### Register services with Scrutor and lifetime markers

Reference the `Scrutor` NuGet package from `backend/src/Application/Application.csproj`. Copy the three bundled interfaces into `backend/src/Application/Interfaces/MarkerInterfaces`, preserving the `Application.Interfaces.MarkerInterfaces` namespace. These empty interfaces declare the intended dependency injection lifetime.

| Marker file | When to use it |
| --- | --- |
| [IScopedService.cs](../assets/scrutor/IScopedService.cs) | One instance per scope. Use it for Application use cases such as `CreateBuildingUseCase`, and for services that depend on request-scoped state or a scoped database context. |
| [ISingletonService.cs](../assets/scrutor/ISingletonService.cs) | One instance per application service provider. Use it for services that can safely be shared across requests, such as `PermissionCatalog`. Keep scoped dependencies out of singletons. |
| [ITransientService.cs](../assets/scrutor/ITransientService.cs) | A new instance on each resolution. Use it when consumers need independent instances and the service does not require a shared lifetime. |

Copy [MarkedServiceRegistration.cs](../assets/scrutor/MarkedServiceRegistration.cs) into `backend/src/Application/ServiceCollection`. Its `AddMarkedServices(Assembly assembly)` extension scans the supplied assembly for public and internal classes that implement one of the markers. It registers each implementation as itself and through its service interfaces, excluding the lifetime markers from the registered contracts. Give each scanned service exactly one lifetime marker.

- Call `AddMarkedServices(AssemblyReference.Assembly)` in Application's `AddApplication()` and from the Infrastructure registration path reached by `AddInfrastructure()`. Each call uses its own layer's `AssemblyReference`.
- For marked Presentation services, call `AddMarkedServices` from `Program.cs` before building the host. Pass the Presentation assembly using a controller type from that project, such as `typeof(AuthController).Assembly` for a project with `AuthController`.
- Keep framework registrations, hosted services, and explicit instance and factory registrations in the layer that owns them.

**Why.** The marker makes the intended lifetime visible on the class. The shared Scrutor scan applies the same convention across layers and lets controllers inject concrete use cases while other consumers resolve service interfaces.

## Provide current request identity through ICurrentUser

Always create `backend/src/Application/Interfaces/ICurrentUser.cs` and implement it in `backend/src/Presentation/Identity/CurrentUser.cs`. Application use cases inject `ICurrentUser`. Presentation reads the authenticated request principal through `IHttpContextAccessor`. In `Program.cs`, register `AddHttpContextAccessor()` and let the Presentation Scrutor scan register `CurrentUser` as a scoped implementation of `ICurrentUser` through `IScopedService`.

**Why.** Application can identify the caller through its own contract while Presentation owns HTTP and claim parsing. Each use case still checks the caller's current permissions and access to the target resource.

The bundled files show a multi-tenant SaaS implementation. It exposes the authenticated user's ID, session ID, company ID, and role. The adapter reads claims from an authenticated identity and returns `null` for missing or invalid identifiers and unrecognized roles.

| SaaS example file | Destination in the backend |
| --- | --- |
| [ICurrentUser.cs](../assets/current-user/ICurrentUser.cs) | `backend/src/Application/Interfaces/ICurrentUser.cs` |
| [CurrentUser.cs](../assets/current-user/CurrentUser.cs) | `backend/src/Presentation/Identity/CurrentUser.cs` |
| [AuthenticationClaimNames.cs](../assets/current-user/AuthenticationClaimNames.cs) | `backend/src/Application/Common/Security/AuthenticationClaimNames.cs` |
| [UserRole.cs](../assets/current-user/UserRole.cs) | `backend/src/Domain/Enums/UserRole.cs` |

For a different project, keep the two primary files and their layer responsibilities. Adapt the interface, ID types, role definitions, and claim mapping to the project's authentication provider and tenancy model. For example, a single-tenant application can omit `CompanyId` and its claim constant. Reuse the new project's existing role and claim definitions where they apply.

### Secure login and token renewal

When building login, use short-lived JWT access tokens and rotating refresh tokens. Organize sign-in, refresh, sign-out, and current-user operations as separate Application slices. Define the browser credential flow, session revocation, CSRF defenses, shared login limits, and public deployment protections before implementing authentication. Follow the [login and security guide](login-security.md) for the observed implementation pattern, deployment requirements, and verification scenarios.

**Why.** Access tokens keep ordinary API requests separate from credential renewal. Rotation, expiry, and revocation limit how long a compromised session can be used, while browser and traffic controls protect the endpoints that manage it.

## Keep the database schema synchronized

Create `backend/projectSchema.dbml` when defining the initial database schema. Represent every application-managed table, including operational tables, with a matching DBML table and an entity in `backend/src/Domain/Entities` under `Domain.Entities`.

Define `IAppDbContext` in `Application/Interfaces` with the `DbSet<TEntity>` properties and `SaveChangesAsync` required by the project's slices. Add the EF `Database` facade when a use case needs relational operations such as a transaction. Implement the interface on `Infrastructure/Persistence/AppDbContext.cs`, register the context with Npgsql, and resolve `IAppDbContext` to that same scoped instance. Keep feature queries in their slices or feature-specific shared files.

For every change to the persisted model or its relationships, update the affected entities, EF Core mappings, and `backend/projectSchema.dbml`, and generate a new EF Core migration in the same task. Check that the DBML and EF Core model agree on persisted columns, nullability, keys, relationships, and applicable constraints and indexes. Review the migration and model snapshot against the intended change, then build the affected projects.

**Why.** Reviewing the entity model, schema documentation, and migration together catches drift before deployment.

### Keep EF Core entity configurations in Infrastructure

Put each entity mapping in its own `<Entity>Configuration.cs` file under `backend/src/Infrastructure/Persistence/configuration`, with lowercase `configuration`. Implement `IEntityTypeConfiguration<TEntity>` and use `Configure(EntityTypeBuilder<TEntity> builder)` to define tables, columns, keys, relationships, constraints, and indexes as needed. For example, `BuildingConfiguration.cs` implements `IEntityTypeConfiguration<Building>` and defines the `buildings` table, its Company foreign key, and its index.

In `AppDbContext.OnModelCreating`, call `modelBuilder.ApplyConfigurationsFromAssembly(AssemblyReference.Assembly)` using Infrastructure's assembly reference. Update the mapping, `projectSchema.dbml`, and migration together when the persisted schema changes.

Define navigation properties for both sides of mapped relationships and align nullability with the foreign key. Choose constraints and delete behavior from the feature's retention and lifecycle rules.

**Why.** Each entity's database mapping has one place to review, Domain entities stay independent of EF Core, and the assembly scan applies the mappings without a separate registration for each entity.

The configuration classes use the `Infrastructure.Persistence` namespace even though the folder is `configuration`. See [query and write conventions](application-patterns.md#query-and-write-conventions) for column naming, enum mapping, indexes, and delete behavior.

### Apply pending migrations when the host starts

Create `backend/src/Infrastructure/Persistence/DatabaseMigrationHostedService.cs` as an `IHostedService`. Use the [startup migration implementation and registration](production-operations.md#apply-migrations-at-host-startup). The service applies existing EF Core migrations in `StartAsync` before the API accepts requests when `DatabaseMigrations:Enabled` is `true`. Set it to `true` in Development and default it to `false` in Production so deployments can control when migrations run.

**Why.** Development startup brings the configured database up to date automatically. A dedicated migration service keeps schema changes in Infrastructure and lets several starting instances coordinate access to the same database.

## Keep Infrastructure options in one folder

Place all Infrastructure-owned configuration classes in `backend/src/Infrastructure/Options`. Use one strongly typed class per configuration section, name it with an `Options` suffix, and define the section name once on that class. Bind the class in the relevant `Infrastructure/ServiceCollection` registration extension and validate critical settings at startup. Keep Application and HTTP-specific options in their owning layers.

Examples include `JwtOptions.cs` for token settings, `FileStorageOptions.cs` for file storage, `DatabaseMigrationOptions.cs` for migration startup, and `TokenCleanupOptions.cs` for a cleanup worker. Name other worker options after the jobs they configure.

**Why.** The folder gives Infrastructure settings a predictable home. Typed settings make consumer dependencies explicit, and startup validation catches invalid configuration before services start work.

### Store configuration values in Presentation appsettings

Put shared, non-secret settings in `backend/src/Presentation/appsettings.json`. Group related values into named JSON sections that match their options classes. Use `appsettings.Development.json` or the matching `appsettings.<Environment>.json` for environment-specific overrides. Read and bind these values at startup or in the owning registration extension, then inject the typed options where needed.

- Configure environment-specific settings, URLs, timeouts, token lifetimes, retry limits, and background job intervals through configuration. Store non-sensitive values in `appsettings.json` and environment-specific configuration files. Supply secrets through .NET User Secrets, environment variables, or a deployment secret store. Preserve Docker and Linux compatibility and keep sensitive values out of logs and error responses.

This excerpt shows the configuration format with sample values. Choose timeouts and limits that match the project's requirements.

```json
{
  "Jwt": {
    "AccessTokenLifetime": "00:05:00"
  },
  "Session": {
    "AbsoluteLifetime": "7.00:00:00",
    "InactivityTimeout": "1.00:00:00",
    "RefreshTokenLifetime": "1.00:00:00"
  },
  "DatabaseMigrations": {
    "Enabled": false,
    "MaxConnectionAttempts": 5,
    "ConnectionRetryDelay": "00:00:02"
  }
}
```

Environment variables use `__` for nested keys, such as `Jwt__SigningKeyBase64` or `DatabaseMigrations__Enabled`.

**Why.** Grouped defaults make settings easy to find. Environment overrides let each deployment supply its own values, and secret storage keeps credentials out of checked-in JSON.

### Options Interface Selection

- Use `IOptions<T>` when values can stay fixed for the lifetime of the running application.
- Use `IOptionsSnapshot<T>` in scoped services that need updated values between requests or scopes.
- Use `IOptionsMonitor<T>` when singleton services, hosted services, or other components need to observe configuration reloads. Read `CurrentValue` when starting an operation that needs the latest settings.
- Match options access to the consumer's lifetime. A singleton or hosted service that needs scoped options must resolve them within an explicit scope for that operation.

**Why.** Matching the interface to the consumer's lifetime makes configuration reloads predictable and keeps scoped dependencies within the operation that uses them.

## Run PostgreSQL

Run `docker compose up --build` from the repository root to start the full stack. Compose stores database files in the `postgres-data` volume and keeps PostgreSQL on the internal network. Use the root `.env.example` template to configure an ignored `.env` with a PostgreSQL password before first startup.

For a backend running outside Compose, configure `ConnectionStrings:ProjectName` in .NET User Secrets or set `ConnectionStrings__ProjectName` to the connection string for a reachable PostgreSQL instance. Replace `ProjectName` with the connection-string name the backend reads.

**Why.** The volume preserves local data between container runs, and the internal network lets the API reach PostgreSQL without publishing the database port. A backend running directly can use its own connection settings.

## Organize Application into vertical slices

- Create one folder under `backend/src/Application/Features` per business capability. Give each operation its own slice, such as `Features/Units/Create` or `Features/Units/Details`. Use a subgroup when related operations share a narrower capability, such as `Users/Permissions/Get` and `Users/Permissions/Replace`.
- Keep the use case, its validator, and operation-specific request and response types together. Put feature-wide contracts, DTOs, errors, and helpers at the feature root when multiple slices share them. Use `Application/Common` for code shared across features.
- Implement each feature endpoint's operation in its Application slice. Declare its HTTP route in the feature's controller under `backend/src/Presentation/Controllers`. The controller binds the request, directly invokes the use case through dependency injection, and maps its result to HTTP. Keep business decisions in Application and persistence implementations in Infrastructure.

Use the [feature examples and Units walkthrough](vertical-slices.md) to see what goes inside each feature, including a complete example layout and the mapping from each HTTP endpoint to its slice. Use [application patterns](application-patterns.md#follow-a-request-through-the-layers) for a read and a write traced through every layer, the [use case and controller shape](application-patterns.md#shape-of-a-use-case-and-its-contracts), [access checks](application-patterns.md#check-access-inside-the-use-case), and [concurrency protection](application-patterns.md#protect-concurrent-and-repeated-writes).

**Why.** A developer can find the code that changes together for a single operation in one place, while related slices can reuse their feature's contracts.

### Inherit from a shared API controller

Copy the bundled [ApiController.cs](../assets/presentation/ApiController.cs) into `backend/src/Presentation/Controllers`. Keep it as `public abstract class ApiController : ControllerBase` with `[ApiControllerAttribute]`. Have every concrete API controller inherit from `ApiController`.

Use the base controller's `ErrorResponse(result.Error)` for failed use cases. It maps the shared Application `Error` to an HTTP status and Problem Details, sets `Retry-After` when the error includes a delay, and omits error details for server failures. Keep route definitions, request binding, and action-specific success responses in the feature controllers.

**Why.** A single base controller applies the DRY principle by keeping common HTTP behavior in one place. Every controller gives clients the same error format and status mapping without repeating the conversion logic.

## Handle request exceptions in global middleware

Copy the bundled [GlobalExceptionHandlingMiddleware.cs](../assets/presentation/GlobalExceptionHandlingMiddleware.cs) into `backend/src/Presentation/Middleware`. In `Program.cs`, register `builder.Services.AddProblemDetails()` and apply the project's localization customizer there when needed. Put `app.UseMiddleware<GlobalExceptionHandlingMiddleware>()` after request localization, when enabled, and before middleware and endpoints whose exceptions it should handle.

- Return expected business failures through `Result` and map them with `ApiController.ErrorResponse`. Let exceptions from the request pipeline reach the global middleware.
- The middleware turns FluentValidation exceptions into `400` Problem Details with field errors and preserves the status from a `BadHttpRequestException`. Unexpected exceptions produce a generic `500` with a trace ID, and the middleware logs the exception type and stack trace for diagnostics.
- If the client aborts, the middleware uses `499` where it can still set the status. If an unexpected failure occurs after the response has started, it logs the failure and aborts the response.

**Why.** One handler gives clients a consistent exception response and keeps internal diagnostics in the logs. The trace ID lets maintainers correlate a client report with the request without exposing the exception details.

## Configure the Presentation request pipeline

In `backend/src/Presentation/Program.cs`, register controllers, the project's authentication scheme and authorization policies, and a CORS policy when cross-origin browser access is needed. After `builder.Build()`, order the core pipeline as shown. Include `UseCors()` when the project has a CORS policy to apply.

```csharp
app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
```

Routing selects the endpoint so CORS and authorization can use its metadata. CORS runs before authentication and authorization so browser preflight requests can be handled. Authentication establishes the caller's identity before authorization evaluates the endpoint's policies. `MapControllers()` registers the controller endpoints. [Microsoft's ASP.NET Core middleware guidance](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/#middleware-order)

Add the following pipeline components when the backend needs them. Preserve their relative order.

| Component | Where to put it and why |
| --- | --- |
| `UseForwardedHeaders()` | Run it first when the backend is behind a configured, trusted reverse proxy. Downstream components can then use the original request scheme and client IP. |
| `UseRequestLocalization()` | Run it before the global exception handler when the API localizes responses. Errors use the selected request culture. |
| `UseMiddleware<GlobalExceptionHandlingMiddleware>()` | Run it early, before status code pages, routing, and endpoint execution, so it can handle failures from downstream components. |
| `UseStatusCodePages()` | Add it after the exception handler to provide a response body for otherwise empty HTTP error responses. |
| `UseHttpsRedirection()` and `UseHsts()` | Configure them before routing according to where the deployment handles HTTPS. For example, the API can redirect to HTTPS in Development and add HSTS on production HTTPS responses if the application owns that header. |
| `UseWhen(..., auth => auth.UseMiddleware<AuthenticationRequestMiddleware>())` | If the auth flow needs a dedicated branch, place it after routing and CORS, before authentication. Apply auth-specific headers and rate limits only to the project's auth routes. |

Map OpenAPI and Scalar in Development as described in the backend stack. Finish startup with `await app.RunAsync()`. Keep additional middleware ordered by what it needs from earlier components and which later requests or responses it should handle.

Three settings belong with this pipeline:

- Set the authorization fallback policy to require an authenticated user, so an endpoint is protected unless it declares `[AllowAnonymous]`.
- Configure forwarded headers from options: trust nothing when no proxy is configured, and accept only the listed proxy addresses otherwise.
- [Localize Problem Details](application-patterns.md#localize-problem-details) when the API supports more than one language.

## Put shared Application code in Common

Create `backend/src/Application/Common` for types and helpers shared across Application features. Group them by responsibility. Keep code used by a single feature in its owning feature or use-case folder.

**Why.** Shared behavior has one home, and the folder names make it clear where to find and update it.

Use these examples to choose folders for the backend. Create each folder when the project needs the responsibility it covers.

| Example under `Application/Common` | Why it belongs there |
| --- | --- |
| `Measurements/` | `AreaMeasurements.cs` gives features a shared way to handle area units and conversions. |
| `Permissions/` | `PermissionCatalog.cs` and `CurrentEmployeePermissions.cs` give features shared permission definitions and checks. |
| `Persistence/` | `DatabaseErrorStates.cs` gives use cases a shared vocabulary for persistence failures. |
| `Results/` | `Result.cs`, `ResultOfT.cs`, `Error.cs`, and `ErrorType.cs` give use cases a consistent way to report outcomes. |
| `Security/` | `AccountEligibility.cs` and `OwnerCompanyAccess.cs` apply shared access policies consistently across features. |
| `Storage/` | `UploadedFile.cs` and `FileStorageStaging.cs` let file-handling use cases share the same upload and staging conventions. |

A standalone helper can sit directly in `Common` when it needs no folder of its own. For example, `UtcCalendar.cs` can give features a shared way to calculate UTC calendar dates.

### Use the bundled Result pattern

Use the bundled Result implementation for expected use-case outcomes. Copy all four files into `backend/src/Application/Common/Results` and keep the `Application.Common.Results` namespace.

- [Result.cs](../assets/results/Result.cs) defines the success and failure factories and enforces that only successful results carry `Error.None`.
- [ResultOfT.cs](../assets/results/ResultOfT.cs) defines `Result<T>` and makes `Value` available only on success.
- [Error.cs](../assets/results/Error.cs) defines structured errors with a code, description, category, and an optional retry delay. Rate-limit errors require a positive retry delay.
- [ErrorType.cs](../assets/results/ErrorType.cs) defines the error categories.

Return `Result` for operations without a response value and `Result<T>` for operations that return one. Use the factory methods for expected outcomes. Check success before accessing `Value`. Map errors to HTTP Problem Details in Presentation and let unexpected exceptions reach the application's exception handler.

**Why.** This shape makes expected failures explicit, keeps application errors independent of HTTP, and gives controllers one consistent way to map outcomes to responses.

## Verify behavior before completion

Build the backend solution and run the real PostgreSQL integration suite when scaffolding or changing backend behavior. Test affected business rules, failure paths, and the HTTP contract in the owning layer. Review the diff against the confirmed requirements and report what passed and what remains unverified. Follow the integration testing guide for [real dependencies and isolation](integration-testing.md#real-dependencies-and-isolation), [clean test code](integration-testing.md#clean-test-code), and [run commands](integration-testing.md#run-and-report).

**Why.** A successful compile establishes that the layers fit together. Integration tests verify that the actual database, dependency wiring, and HTTP behavior uphold the project's rules.

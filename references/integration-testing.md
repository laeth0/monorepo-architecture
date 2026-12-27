# Integration testing against PostgreSQL

Use xUnit v3 integration tests for changed or new backend behavior in the same task. Add a test for the reported scenario when fixing a bug. Add another test category only if the project requests it. Verify business outcomes through returned results, persisted data, and HTTP responses.

## Layout and tools

Place these projects under `backend/tests` in the solution's `/tests/` folder. Keep shared project settings and xUnit references in `backend/tests/Directory.Build.props`. Mark the shared support project as a class library.

| Project | Responsibility |
| --- | --- |
| `Application.IntegrationTests` | Resolve actual use cases, run them as a test user, and verify returned results, persisted state, validation, and access rules. Mirror `Features/<Feature>/<UseCase>` in test paths. |
| `Infrastructure.IntegrationTests` | Exercise migrations, actual PostgreSQL constraints and locking, hosted workers, and storage behavior. |
| `Presentation.IntegrationTests` | Exercise HTTP contracts, authentication, authorization, tenant isolation, and Problem Details including supported languages. |
| `IntegrationTests.Support` | Share `WebApplicationFactory<Program>`, the PostgreSQL fixture, builders, and helpers. Use Testcontainers for PostgreSQL, Shouldly for assertions, and `FakeTimeProvider` for time-dependent scenarios. |

## Real Dependencies and Isolation

- Use a real PostgreSQL database in Docker through Testcontainers, with the same major version as `compose.yaml`. Do not use in-memory or SQLite providers, because they do not enforce PostgreSQL behavior such as `citext`, check constraints, composite keys, and locks.
- Start one container per test assembly run. Create the schema by applying the real EF Core migrations once into a template database, and give each test class its own database cloned from it. Classes run in parallel and tests inside a class run sequentially. A migration that cannot be applied must fail the run.
- Run the application through `WebApplicationFactory` with test configuration, a `FakeTimeProvider`, and a controllable current user, so a test can call a use case as a given user or call the API through HTTP. Keep production code free of test-only branches. Use only throwaway generated secrets and never real credentials.
- Each test creates its own Companies, users, and data through builders. Tests must not depend on execution order, shared mutable state, wall-clock time, sleeps, or the contents of another test's database.

Adapt the test builders to the project's data model. Create Company fixtures when the project uses Company tenancy.

For HTTP authentication tests, sign in through the real API when it owns sign-in. For an API that relies on an external identity provider, use test tokens from an isolated test issuer and send them through the real bearer and authorization middleware. Where necessary, expose the top-level `Program` to `IntegrationTests.Support` through `InternalsVisibleTo`.

**Why.** PostgreSQL-specific behavior such as relationships, locks, and constraints needs the real provider. Separate databases and a controllable clock allow deterministic tests while exercising production wiring.

## Shared fixtures

Start `IntegrationTests.Support` from the bundled files. Replace `ProjectName`, and adapt the identity members to the project's `ICurrentUser`.

| Template | Destination under `backend/tests/` | What it provides |
| --- | --- | --- |
| [Directory.Build.props](../assets/integration-tests/Directory.Build.props) | `Directory.Build.props` | Shared target settings and xUnit v3 packages for projects that set `IsTestProject` |
| [PostgresFixture.cs](../assets/integration-tests/IntegrationTests.Support/PostgresFixture.cs) | `IntegrationTests.Support/` | One container, a migrated template database, and a clone for each test class |
| [TestApplicationFactory.cs](../assets/integration-tests/IntegrationTests.Support/TestApplicationFactory.cs) | `IntegrationTests.Support/` | The real host with test settings, a fake clock, and a swappable current user |
| [TestIdentity.cs](../assets/integration-tests/IntegrationTests.Support/TestIdentity.cs) | `IntegrationTests.Support/` | The signed-in person for a use-case scope |
| [TestApp.cs](../assets/integration-tests/IntegrationTests.Support/TestApp.cs) | `IntegrationTests.Support/` | The per-class fixture: `RunAsAsync`, `RunAnonymouslyAsync`, `ArrangeAsync`, `QueryAsync`, `CreateApiClient` |
| [ResultAssertions.cs](../assets/integration-tests/IntegrationTests.Support/ResultAssertions.cs) | `IntegrationTests.Support/` | `ShouldSucceed` and `ShouldFailWith` with readable failures |
| [AssemblyFixture.cs](../assets/integration-tests/Application.IntegrationTests/AssemblyFixture.cs) | each test project | Registers the PostgreSQL fixture for that assembly |

A test project needs `<IsTestProject>true</IsTestProject>`, a reference to `IntegrationTests.Support`, and a reference to the layer it tests. The support project is a plain class library that references `Presentation` and these packages: `xunit.v3.extensibility.core`, `Shouldly`, `Testcontainers.PostgreSql`, `Microsoft.AspNetCore.Mvc.Testing`, and `Microsoft.Extensions.TimeProvider.Testing`. The templates also need `Presentation` to declare `InternalsVisibleTo` for the support project, and the current-user adapter to be registered as itself as well as `ICurrentUser`, which the lifetime-marker scan does.

How each layer uses them:

| Layer | Arrange | Act | Assert |
| --- | --- | --- | --- |
| Application | Builders or `ArrangeAsync` | Resolve the use case inside `RunAsAsync` | The `Result` and `QueryAsync` |
| Infrastructure | `ArrangeAsync` | Advance `TestApp.Time` for workers, or use the provider directly | Persisted rows and stored files |
| Presentation | Sign in through the real endpoint, in a support helper the project writes | Call the API with a client from `CreateApiClient` | Status, headers, Problem Details, language |

The clock starts at a fixed instant. After advancing it past a session timeout, renew the test identity's session. Where a test must observe real concurrency, such as waiting until a background task has committed, poll a condition with a bounded timeout instead of sleeping for a fixed time.

## Clean Test Code

- Follow Arrange, Act, Assert and test one behavior per test. Use `[Theory]` for boundary values and equivalent cases.
- Assert observable outcomes: returned results and errors, persisted state, and HTTP responses. Do not assert implementation details such as private calls or query shapes.
- Keep logic out of tests. Move repeated setup into builders and helpers with intention-revealing names. Name meaningful values with constants instead of unexplained literals.
- Pass cancellation tokens, dispose scopes and clients, and keep each test fast and deterministic.
- Drive background workers by advancing the `FakeTimeProvider` instead of waiting.

Exercise affected scenarios such as denied access, duplicate or concurrent requests, and partial failures when relevant.

**Why.** Focused assertions let tests describe the public behavior and stay useful as implementation details change. A controllable clock makes time-sensitive checks repeatable.

## Run and report

Run commands from `backend/` with Docker available. Select the Microsoft Testing Platform runner in `backend/global.json`. Replace `ProjectName.slnx` with the actual solution filename.

```powershell
$solution = 'ProjectName.slnx'
dotnet build $solution
dotnet test --solution $solution
dotnet test --project tests/Application.IntegrationTests
```

The last command is the targeted form for one layer. Run the solution suite for backend completion. Report the scenarios covered, relevant failures, and any checks that remain unverified. Measure business-logic coverage when requested and report against a target only when the project defines one.

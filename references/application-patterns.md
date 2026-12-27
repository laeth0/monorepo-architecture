# Application patterns

Read this when writing or changing a use case, controller, query, or background worker. [The backend reference](backend.md) defines the layers; this file shows how a feature is built inside them. Customers, leases, and companies are **example** domains.

Sections marked **PostgreSQL and EF Core** are provider-specific. With another database, keep the intent (tenant scoping, atomic writes, conflict detection) and use that provider's mechanism.

## Contents

- [Follow a request through the layers](#follow-a-request-through-the-layers)
- [Shape of a use case and its contracts](#shape-of-a-use-case-and-its-contracts)
- [Check access inside the use case](#check-access-inside-the-use-case)
- [Protect concurrent and repeated writes](#protect-concurrent-and-repeated-writes)
- [Query and write conventions](#query-and-write-conventions)
- [Localize Problem Details](#localize-problem-details)
- [Background workers](#background-workers)
- [Why the architecture looks like this](#why-the-architecture-looks-like-this)

## Follow a request through the layers

The `Customers` feature has both reads and writes:

```text
Presentation/Controllers/CustomersController.cs      route, binding, HTTP result
Application/Features/Customers/
├── Create/CreateCustomerUseCase.cs
├── Delete/DeleteCustomerUseCase.cs
├── Details/GetCustomerUseCase.cs
├── List/                        ListCustomersQuery, ListCustomersUseCase, ListCustomersValidator, CustomerPage
├── Update/UpdateCustomerUseCase.cs
├── SaveCustomerRequest.cs       shared by create and update
├── SaveCustomerValidator.cs     shared by create and update
├── CustomerDetails.cs           response DTO with its EF projection
├── CustomerErrors.cs            stable error codes and safe messages
└── CustomerFields.cs            length limits used by validator and EF mapping
Application/Common/Security/OwnerCompanyAccess.cs    shared tenant access
Application/Interfaces/IAppDbContext.cs
Infrastructure/Persistence/AppDbContext.cs
Infrastructure/Persistence/configuration/CustomerConfiguration.cs
```

**Read (`GET /api/customers`).** Middleware and authorization run, the controller binds `ListCustomersQuery` from the query string and calls `ListCustomersUseCase`. The use case checks access, validates paging bounds, filters by tenant with `AsNoTracking()`, orders by name then ID, projects to `CustomerDetails`, and returns `Result<CustomerPage>`. The controller returns `200`.

**Write (`POST /api/customers`).** The controller binds the body and calls `CreateCustomerUseCase`. The use case checks access, normalizes and validates the request, adds the entity with the tenant ID taken from the verified identity (never from the body), saves, and returns the DTO. The controller returns `201` with `CreatedAtAction`. A validation failure becomes `400` Problem Details in the global middleware.

## Shape of a use case and its contracts

```csharp
public sealed class CreateCustomerUseCase : IScopedService
{
    private readonly IAppDbContext _dbContext;
    private readonly OwnerCompanyAccess _access;
    private readonly IValidator<SaveCustomerRequest> _validator;

    public CreateCustomerUseCase(IAppDbContext dbContext, OwnerCompanyAccess access,
        IValidator<SaveCustomerRequest> validator)
    {
        _dbContext = dbContext;
        _access = access;
        _validator = validator;
    }

    public Task<Result<CustomerDetails>> ExecuteAsync(SaveCustomerRequest request,
        CancellationToken cancellationToken) =>
        _access.ExecuteAsync(async companyId =>
        {
            var values = request.Normalize();
            await _validator.ValidateAndThrowAsync(values, cancellationToken);
            var customer = new Customer { Id = Guid.NewGuid(), CompanyId = companyId, FullName = values.FullName! };
            _dbContext.Customers.Add(customer);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success(new CustomerDetails(customer.Id, customer.FullName));
        }, Result.Failure<CustomerDetails>, cancellationToken);
}
```

```csharp
[HttpPost]
[RequestSizeLimit(MaxCustomerBodyBytes)]
public async Task<ActionResult<CustomerDetails>> Create([FromBody] SaveCustomerRequest request,
    [FromServices] CreateCustomerUseCase useCase, CancellationToken cancellationToken)
{
    var result = await useCase.ExecuteAsync(request, cancellationToken);
    return result.IsSuccess
        ? CreatedAtAction(nameof(Details), new { id = result.Value.Id }, result.Value)
        : ErrorResponse(result.Error);
}
```

- One public method, `ExecuteAsync`, taking a `CancellationToken` and returning `Result` or `Result<T>`.
- Controllers take use cases with `[FromServices]` in each action. They set the route (`api/<plural-kebab-resource>`, `{id:guid}`), authorization, request size limit, and cache headers, and translate results: `200`, `201` for create, `204` for update and delete.
- Request records reject unknown members with `[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]`, which blocks overposting, and have a `Normalize()` method that trims input before validation.
- Validators are `internal sealed` FluentValidation classes. Each rule has an actionable message.
- Errors are `static readonly` fields in `<Feature>Errors`, with codes shaped like `Customer.NotFound`.
- A `<Feature>Fields` class holds length limits, used by the validator and the EF mapping so they cannot drift.
- Response DTOs are records that may expose a static `Projection` expression for queries.
- List queries are records with `Page` and `PageSize`, named default and maximum constants, and a validator. Pages return `Items`, `Page`, `PageSize`, and `TotalCount`.

## Check access inside the use case

Controller `[Authorize]` attributes and a fallback policy that requires an authenticated user are the first gate. They do not prove the caller still has access. Put that check in one Application helper per access rule, such as `OwnerCompanyAccess`, and run the operation inside it:

1. Require the identity fields from `ICurrentUser` and the expected role.
2. Begin a transaction.
3. Lock the tenant row, shared for ordinary operations and exclusive for operations that must not overlap others.
4. Re-check the session, account, and tenant eligibility against current data.
5. Run the operation with the verified tenant ID.
6. Commit only when the result succeeds; disposal rolls back otherwise.

Every tenant-owned query and write filters by that tenant ID, including details, updates, deletes, lists, and file downloads. Use one eligibility query for sign-in and protected operations so they cannot disagree.

For fine-grained permissions, keep a permission catalog in `Application/Common/Permissions`, expose authorization requirements and handlers in `Presentation/Identity`, and build the catalog in a hosted lifecycle service at startup so an invalid definition stops the host before it serves requests.

**Why.** An account can be deactivated, moved, or expired after its token was issued. The lock keeps such a change from overtaking the operation.

## Protect concurrent and repeated writes

| Risk | Pattern |
| --- | --- |
| Two editors overwrite each other | A `Guid` version on the record: the client sends it, a mismatch returns a conflict, and every change assigns a new one. When a record has no version, send the original values being changed and reject the request if they no longer match. |
| A retried create makes a second record | Accept an `Idempotency-Key` header, derive the record ID from tenant, record type, and key, and return a conflict that says it was already saved. |
| Two requests both pass a uniqueness or overlap check | Take the tenant or parent row lock before checking, and keep the database constraint as the authority. |
| Deadlocks between multi-row operations | Acquire locks in one documented order, such as tenant, user, session, token; lock two tenants in ID order. |
| Several reads must agree | Run them in a repeatable-read transaction. |

A check in code gives the friendly message; the constraint gives the guarantee. Catch the provider error at the write and map it to the same `Error`.

## Query and write conventions

**PostgreSQL and EF Core.**

- Name tables and columns explicitly in `snake_case` in each `IEntityTypeConfiguration`.
- Map enums to PostgreSQL enum types with `MapEnum` when configuring Npgsql, and declare extensions such as `citext` in `OnModelCreating`.
- Index to match the list query: tenant, sort column, then ID.
- Use `DeleteBehavior.Restrict` on tenant foreign keys unless the lifecycle rules say a delete cascades.
- Update and delete single records with `ExecuteUpdateAsync` or `ExecuteDeleteAsync` filtered by tenant and ID; zero affected rows means not found.
- Map `SqlState` `23503` (foreign key) and `23505` (unique) to conflict errors through named constants in `Application/Common/Persistence/DatabaseErrorStates.cs`.
- Take row locks with parameterized `FromSql(... FOR UPDATE)` or `FOR SHARE` behind an Application interface implemented in Infrastructure.

## Localize Problem Details

For an API with more than one language:

- Configure request localization from `Accept-Language` only, with named supported cultures and a default.
- Register `AddProblemDetails` with a customizer that translates `title`, `detail`, and field errors and sets `Content-Language`.
- Keep translations in `Presentation/Localization/ProblemDetailsLocalization.<culture>.resx`, **keyed by the exact English text**. Every new validation or error message needs its entry in the same task, or it is returned in English.
- Set `InvalidModelStateResponseFactory` so binding errors are translated, and set `AllowInputFormatterExceptionMessages = false` so parser details never reach clients.

Application stays language-neutral: it returns English text and stable codes, and Presentation translates. When a client must react to one failure specifically, return a stable Problem Details `type` such as `urn:<project>:problem:<Code>` and test it.

## Background workers

Implement a `BackgroundService` in Infrastructure with a typed, validated options class for its interval and batch size.

- Drive it with `PeriodicTimer(interval, timeProvider)` so tests advance a fake clock.
- Create a service scope and a transaction for each item, so one failure does not undo the batch.
- **PostgreSQL:** claim work with `FOR UPDATE SKIP LOCKED` so replicas do not collide, and walk the queue with a keyset cursor.
- Bound each tick by the batch size. Log the exception type, keep running, and retry on a later tick. Make each step safe to repeat and able to catch up after downtime.

## Why the architecture looks like this

Typical business pressures in the feature specifications and the practice that answers each:

| Business need | Practice |
| --- | --- |
| Tenants must never see each other's data | Tenant ID from the verified identity, scoped queries, access helper, cross-tenant tests |
| Access ends when an account or subscription changes | Current-state checks on every request, session revocation, tenant row locks |
| Records have lifecycles and dates | Explicit state transitions in Application, `TimeProvider`, UTC dates, idempotent workers |
| Two people can reserve the same thing | Lock before checking, version tokens, constraints |
| Users work in several languages | Message keys and catalogs, localized Problem Details, right-to-left layout |
| Documents and images are private | `IFileStorage`, authorized downloads, staged uploads with a cleanup queue |

The product rules themselves stay in `docs/requirement/`. Read the owning specification before choosing which of these a feature needs.

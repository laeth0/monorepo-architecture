# Engineering workflow

This guide covers how requirements drive work in every component, then the backend conventions for API, time, persistence, and review. Client conventions are in [web frontend architecture](frontend.md).

## Contents

- [The role of docs/requirement](#the-role-of-docsrequirement)
- [When to read and when to update](#when-to-read-and-when-to-update)
- [Keep specifications usable](#keep-specifications-usable)
- [Confirm and record the business rules](#confirm-and-record-the-business-rules)
- [Design the API and validation boundary](#design-the-api-and-validation-boundary)
- [Use consistent time and persistence conventions](#use-consistent-time-and-persistence-conventions)
- [Review the change](#review-the-change)

## The role of docs/requirement

`docs/requirement/` is the source of business rules for the backend and every client. Approved specifications describe the intended behavior. The code, tests, and other documents are evidence of what happens today. Say which of these a statement is: a confirmed requirement, planned or partial work, or an open decision. When the code and an approved specification disagree, report the difference and ask before choosing.

It also explains why the architecture looks as it does. Tenant isolation in a specification becomes scoping in every use case, a deadline becomes an injected clock and a worker, and a rule that must survive two simultaneous requests becomes a constraint or a lock. [Application patterns](application-patterns.md#why-the-architecture-looks-like-this) maps more of these. Keep the product's own rules in its specifications, not in `AGENTS.md` or in this skill.

| File | Purpose |
| --- | --- |
| `README.md` | Feature index, how to read a specification, identifier prefixes, and maintenance rules |
| `<feature-name>.md` | One living specification per feature, in lowercase kebab-case |
| `open-questions.md` | Decision sheet for the project owner |
| Traceability map and quality checklist | Optional. Use a map when converting requirements from another source, so every item can be traced and counted, and a checklist when the team reviews specifications against fixed criteria |

For a new repository, copy these templates. Where `docs/requirement/` already has specifications, follow their structure and leave the templates unused.

| Template | Destination |
| --- | --- |
| [requirements README](../assets/requirements/README.md) | `docs/requirement/README.md` |
| [feature specification](../assets/requirements/feature-specification.md) | `docs/requirement/<feature-name>.md`, one copy per feature |
| [open questions](../assets/requirements/open-questions.md) | `docs/requirement/open-questions.md` |

## When to read and when to update

Read the index, the affected specification, and the specifications it links to **before** planning or changing a feature, a permission, a validation rule, a lifecycle, or an API contract, and again when reviewing the change. Turn the acceptance criteria into the integration test cases.

Update them in the same task when user-visible behavior, permissions, restrictions, workflows, or expected outcomes change. A purely technical change that keeps the documented behavior needs no update.

## Keep specifications usable

- **Identifiers.** Stories, requirements, and acceptance criteria have stable feature-specific IDs with HTML anchors. Keep the existing scheme, including older IDs that do not fit the current prefixes, and never reuse a retired ID.
- **Cross-feature rules.** One specification owns a shared rule. Others name its ID and link to it. Update all affected specifications together.
- **Clarifications.** Record each confirmed decision with its date in the owning specification, especially when it replaces an earlier statement.
- **Open questions.** Explain why each question is asked, list options with their effects, recommend a default, and leave a line for the decision. Write the sheet in the owner's language. After an answer, move the rule into the specification and remove the question. A specification may also track its own `OQ-` entries.
- **Preservation.** Do not drop or reword a rule unless the approved change calls for it. Before finishing, compare with the previous version and check identifiers, links, and related specifications.

## Confirm and record the business rules

- Read the repository instructions, existing implementation, and related feature specifications first. Maintain one living kebab-case Markdown specification per feature in `docs/requirement/`, with a feature index and relative links. Use the regular engineering workflow and existing document structure for clarification, planning, implementation, and testing.
- Identify the actor, permissions, resource ownership, lifecycle, validation, and expected outcomes for each operation. Confirm the applicable success, invalid input, boundary, forbidden, cross-tenant, duplicate, concurrent, partial failure, and time-dependent scenarios. Include required languages and background work when relevant.
- Ask about decisions that remain unclear or conflict with the implementation. Group unresolved questions in `docs/requirement/open-questions.md` with options and a recommended default. Move confirmed decisions into the owning specification and close the corresponding questions.
- Give stories, requirements, and acceptance criteria stable feature-specific IDs. Keep existing IDs and cross-feature links. Use observable acceptance criteria, preferably Given–When–Then, and document changes to user-visible behavior in the same task. Keep implementation details in their technical docs.
- Before editing a non-trivial feature, outline the affected slices, contracts, data changes, and integration tests. Reuse the closest existing implementation where it matches the confirmed behavior.

**Why.** One place for approved behavior helps the agent distinguish confirmed rules from examples and gives the tests something concrete to verify.

## Design the API and validation boundary

- Give clients a resource-oriented HTTP JSON API. Keep response DTOs explicit and usable by web, mobile, and other clients. Preserve existing routes, status codes, field names, and response shapes unless the task authorizes a change. The backend owns validation, authorization, and data integrity.
- Bind request DTOs and map only the fields the caller may change. Put operation-specific FluentValidation validators in their slices and share a validator at the feature root when the same rules apply to several operations. Apply value and size bounds at the request boundary. Persist uniqueness, relationship, and other integrity rules in PostgreSQL where appropriate.
- Give Application errors stable `Error.Code` values and safe, actionable descriptions. The bundled `ApiController.ErrorResponse` maps these errors to HTTP status and safe Problem Details text. If clients need a machine-readable identifier, agree on a public Problem Details `type` or extension and cover it in the HTTP tests. Keep validation field errors in Problem Details.
- Confirm the supported languages and fallback language for the project. For a localized API, use `Accept-Language` to select a supported language, organize resources under `Presentation/Localization`, and localize both request binding and use-case validation errors. For example, an Arabic and English API can default to English and verify both languages in HTTP tests.
- Resolve request identity through `ICurrentUser`. Check current permissions and access to each target resource in the use case. For tenant-owned records, scope every relevant query and write using the authorized tenant. Apply the same rule to list endpoints, nested resources, and file downloads.

**Why.** Explicit contracts let clients use the same API safely. Authorization and persistence checks still protect the operation when clients send unexpected input or requests arrive concurrently.

## Use consistent time and persistence conventions

- Follow [Dates and Timestamps](backend.md#dates-and-timestamps). Register `TimeProvider.System` in production and replace it with a fake clock in tests. A helper such as `UtcCalendar.DateAt` can derive a UTC calendar date from an instant.
- Use asynchronous I/O and pass the request or worker cancellation token through the use case to its dependencies. Use the scoped `IAppDbContext` for EF queries and writes. Keep context usage sequential and transactions short. Project reads to response DTOs and use no-tracking queries for read-only work.
- For lists, impose a page bound and a stable ordering with a unique tie-breaker. Select indexes from expected filters and ordering, and check generated SQL and query plans if the path is performance-sensitive. Keep the project's existing pagination contract for existing callers.
- Make related writes atomic. For duplicate requests or concurrent state changes, use the constraints, transactions, idempotency keys, or locks that protect the documented invariant. Keep lock acquisition order consistent. Scope retries to transient failures and reconcile uncertain outcomes against persisted state before replaying a write.

**Why.** Explicit clocks and database invariants keep deadlines, concurrent writes, and query results predictable under both tests and production traffic.

## Review the change

Compare the diff against the confirmed specification and affected contracts. Review authorization, schema and migration changes, runtime configuration, and the success and failure cases added to the integration suite. Update affected requirements and reports in the same task. Disclose checks that could not run or facts that still need confirmation.

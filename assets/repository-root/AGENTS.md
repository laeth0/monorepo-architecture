 <!-- openwolf:begin -->
# OpenWolf

This project uses OpenWolf for context management. Read and follow .wolf/OPENWOLF.md at session start. Check .wolf/cerebrum.md before generating code. Grep .wolf/anatomy.md for a file's path before reading it (never read the whole index).
<!-- openwolf:end -->

# Project-Wide Engineering Standards

## 1. Scope and Instruction Hierarchy

- This document defines the global engineering standards for the entire repository.
- These rules apply to the frontend, backend, infrastructure, configuration, tests, and shared resources.
- Follow the additional instructions defined in the relevant directory-level `AGENTS.md` files.
- Backend-specific rules belong in `backend/AGENTS.md`.
- Client-specific rules belong in the client directory's `AGENTS.md`, such as `frontend/AGENTS.md` or `mobile/AGENTS.md`.
- Directory-level instructions extend these global standards and take precedence within their scope when they conflict.

## 2. Code Quality and Design Principles

- Write clean, correct, readable, maintainable, testable, and production-ready code.
- Apply SOLID, DRY, KISS, YAGNI, Separation of Concerns, and the Single Responsibility Principle pragmatically.
- Prefer simplicity over unnecessary complexity.
- Avoid overengineering, premature optimization, and speculative abstractions.
- Keep functions, classes, modules, and components focused on clearly defined responsibilities.
- Prefer composition over inheritance when appropriate.
- Minimize coupling and maximize cohesion.
- Reuse existing implementations when they satisfy the requirements.
- Extract abstractions only when they provide meaningful benefits.
- Remove unused code, imports, variables, and dependencies when they become unnecessary within the scope of the task.
- Do not sacrifice correctness, security, or maintainability for implementation speed.

## 3. Naming and Readability

- Use meaningful, consistent, intention-revealing, and domain-specific names.
- Avoid vague names, unnecessary abbreviations, and generic placeholders.
- Name operations according to their actual behavior.
- Name boolean values according to the conditions they represent.
- Use short variable names only within small, conventional scopes where their meaning is obvious.
- Prefer self-explanatory code over excessive comments.
- Avoid deeply nested control flow when a simpler structure is available.
- Maintain consistent terminology across the frontend, backend, database, APIs, and documentation.
- Follow the established naming and formatting conventions of the relevant technology and codebase.

## 4. No Magic Numbers or Magic Strings

- Do not introduce unexplained magic numbers or magic strings.
- Extract meaningful fixed values into descriptive named constants.
- Use enums, value objects, or strongly typed alternatives where appropriate.
- Centralize shared business constants and policy values within their owning modules.
- Store configurable values in the appropriate configuration mechanism.
- Do not hardcode environment-specific URLs, limits, timeouts, retry counts, or business thresholds when they are intended to be configurable.
- Never hardcode credentials, secrets, API keys, or sensitive connection strings.
- Avoid duplicating the same business constant across multiple locations.
- Do not create unnecessary constants for obvious, self-explanatory literals.

## 5. Architecture and Module Boundaries

- Respect the existing architecture, directory structure, and module boundaries.
- Maintain clear separation between presentation, application, domain, and infrastructure responsibilities where these boundaries exist.
- Place logic in the layer or module responsible for owning it.
- Avoid circular dependencies and unnecessary cross-module coupling.
- Communicate across architectural boundaries through established contracts and interfaces.
- Do not bypass architectural boundaries for convenience.
- Do not introduce new architectural patterns, frameworks, or layers without a concrete requirement.
- Preserve existing architectural decisions unless the task explicitly requires changing them.
- Prefer localized, incremental improvements over large-scale architectural rewrites.

## 6. Business Logic and Data Integrity

- Preserve existing business rules unless explicitly instructed to change them.
- Maintain a clear and authoritative source of truth for business rules and data.
- Do not duplicate authoritative business logic across multiple layers or services.
- Treat the backend as the authority for business validation, authorization, and persistent data integrity.
- Frontend validation may improve user experience but must not replace backend enforcement.
- Consider invalid inputs, boundary conditions, empty states, and unexpected scenarios.
- Consider concurrency, race conditions, duplicate operations, and partial failures where relevant.
- Use atomic operations and transactions when required to preserve data consistency.
- Do not silently modify existing data semantics or business behavior.
- Do not invent undocumented business rules or requirements.

## 7. Frontend and Backend Consistency

- Maintain consistent API contracts between the frontend and backend.
- Ensure request models, response models, field names, data types, and validation rules remain compatible.
- Keep business terminology and status definitions consistent throughout the system.
- Maintain compatibility when modifying shared contracts.
- Evaluate the impact of API changes on existing consumers.
- Update affected consumers when contract changes are explicitly required.
- Do not modify the frontend or backend unnecessarily when the task is limited to one side.
- Report cross-boundary dependencies that cannot be resolved within the requested scope.

### Supported Languages

- Support the project's approved languages across all user-facing features, including navigation, forms, validation messages, and notifications.
- Use the appropriate text direction for each language, such as right-to-left layout for Arabic and left-to-right layout for English. Verify new or updated user-facing features in each supported language.

## 8. Error Handling and Reliability

- Handle errors at the appropriate architectural boundary.
- Never silently swallow unexpected exceptions.
- Do not hide implementation failures behind misleading success responses.
- Distinguish expected business failures from unexpected system failures.
- Consider dependency failures, network failures, timeouts, and unavailable resources where applicable.
- Apply retries only to appropriate transient failures.
- Ensure retryable operations are safe against unintended duplicate effects.
- Do not use error handling as a substitute for correct implementation.

### User-Friendly Error Messages

- Backend and frontend developers must ensure every error message shown to an end user is clear, concise, human-readable, and actionable.
- Describe what happened, explain the cause in plain language when it is known and safe to disclose, and tell the user what they can do next. Use wording specific to the action and problem. When the cause is unknown or cannot be disclosed, acknowledge the problem and offer a safe next step.
- Keep technical jargon, raw exceptions, stack traces, database errors, internal implementation details, and sensitive or security-related information out of user-facing messages. Record technical diagnostics in application logs according to the security and logging rules below.
- Provide user-facing messages in each supported language.
- Preserve the standardized Problem Details response format for backend API errors. The frontend must present the localized, user-facing message from the response or provide a safe, localized fallback when one is unavailable.

| Avoid | Use when applicable |
|---|---|
| `409 Conflict` | This username is already in use. Please choose a different username. |
| `Invalid operation` | This company still has associated users. Remove those users before deleting the company. |
| `Validation failed` | Please enter a valid email address, such as `name@example.com`. |
| `401 Unauthorized` | Your session has expired. Please sign in again. |
| `Internal Server Error` | We couldn't complete your request. Please try again. If the problem continues, contact support. |

## 9. Security and Privacy

- Follow secure coding practices and relevant OWASP recommendations.
- Treat external input and external data as untrusted.
- Validate input at appropriate trust boundaries.
- Enforce authentication and authorization at trusted system boundaries.
- Apply the principle of least privilege and deny access by default.
- Never expose secrets, credentials, tokens, or sensitive information in source code, logs, error responses, or client-side applications.
- Protect sensitive data during storage, transmission, and processing.
- Do not disable security controls to resolve implementation or testing problems.
- Avoid introducing insecure dependencies or configurations.
- Evaluate the security implications of changes before completing a task.

## 10. Configuration and Dependencies

- Separate application configuration from implementation logic.
- Use environment-specific configuration where appropriate.
- Ensure configuration changes are compatible with development, testing, and deployment environments.
- Reuse existing dependencies before introducing new ones.
- Introduce external dependencies only when they provide a clear benefit.
- Evaluate compatibility, security, maintainability, and licensing when adding dependencies.
- Do not upgrade unrelated dependencies as part of a feature or bug fix.
- Keep dependency manifests and lock files consistent when dependencies change.

## 11. Performance and Resource Management

- Write appropriately efficient code without premature optimization.
- Avoid unnecessary computation, network requests, database operations, and resource allocations.
- Consider scalability and resource consumption when implementing significant workflows.
- Manage resources according to their intended lifecycles.
- Avoid unbounded operations where input size or workload may grow significantly.
- Use evidence and measurements when performing significant performance optimizations.
- Do not introduce caching or other optimization mechanisms without considering consistency and invalidation.

## 12. Logging and Observability

- Use the project's established logging and observability mechanisms.
- Provide meaningful diagnostic information for important operations and failures.
- Use appropriate log levels.
- Include relevant context and correlation identifiers where applicable.
- Avoid excessive, duplicated, or unnecessary logging.
- Never log secrets, credentials, tokens, or unnecessary personal information.
- Preserve existing monitoring and diagnostic capabilities when modifying workflows.
- Ensure important failures can be investigated without exposing sensitive data.

## 13. Comments and Documentation

- Prefer self-explanatory code.
- Use comments to explain why a decision was made rather than what obvious code does.
- Document complex business rules, architectural decisions, constraints, trade-offs, and non-obvious behavior.
- Do not add redundant, misleading, or unnecessary comments.
- Update relevant documentation when behavior, contracts, configuration, or architecture changes.
- Keep documentation consistent with the actual implementation.
- Remove obsolete comments and documentation within the scope of the change.

## 14. Testing and Validation

- Follow the existing testing strategy and conventions.
- Write or update tests for new functionality, changed business behavior, and bug fixes.
- Cover important success scenarios, failure scenarios, and edge cases.
- Add regression tests for reproducible bugs where practical.
- Prefer deterministic, isolated, and meaningful tests.
- Test observable behavior rather than unnecessary implementation details.
- Run relevant builds, tests, linting, formatting checks, and type checks after making changes.
- Do not modify or weaken tests solely to make an incorrect implementation pass.
- Do not claim that validation passed unless it was actually executed successfully.
- Clearly report any validation that could not be performed and explain why.

## 15. AI Agent Implementation Workflow

### Before Implementation

- Understand the requested objective, scope, requirements, and acceptance criteria.
- Read the applicable `AGENTS.md` files.
- Inspect the relevant existing implementation and documentation.
- For feature work, read the affected specifications under `docs/requirement/` as the source of business rules. Follow the regular engineering workflow in this section for implementation.
- Follow the existing project architecture, coding conventions, and established engineering practices for development. Do not use Spec Kit skills, commands, templates, workflows, or conventions for any task, including implementation planning, task breakdown, coding, testing, and documentation.
- Identify affected components, dependencies, contracts, and business rules.
- Search for reusable components, services, utilities, and established patterns.
- Identify important risks, edge cases, and possible regressions.
- For non-trivial changes, establish a clear implementation plan before editing.

### Clarification Before Implementation

- When working as Claude Code, Codex, or any other agent, ask the user whenever any requirement, business rule, workflow, scope boundary, or expected behavior is unclear or can be read in more than one way. Do not guess, and do not invent a business rule to fill a gap.
- Do not write or change code, and do not edit requirements, until every part of the task and its business logic is clear. Hand work back only after the agent fully understands it.
- Do not ask what the codebase, `docs/requirement/`, or these standards already answer. Read them first, then ask only what remains open.
- Anticipate the scenarios and test cases the change must handle: success paths, invalid input, boundary values, permissions and tenant isolation when applicable, duplicate and concurrent requests, partial failures, lifecycle and state transitions, background processing, and supported languages. Present them to the user and ask which are expected, so the work covers the scenarios and workflows the project will face.
- Study the target project's domain and workflows before acting on a request. Read the related specifications in `docs/requirement/` and research comparable workflows when external evidence is needed. Ask the user about remaining uncertainties and relevant scenarios the brief has not covered so the whole business flow is addressed.
- Write the questions you cannot resolve yourself, with their options and a recommended default for each, in a Markdown file the user can read, such as [`docs/requirement/open-questions.md`](docs/requirement/open-questions.md). Move each answered question into its specification and remove it from the file.
- Put related questions together, state a recommended default for each, and make each question understandable on its own. Record confirmed decisions in the affected specification under `docs/requirement/`.

### During Implementation

- Make focused changes that directly satisfy the requested requirements.
- Follow the existing project conventions and architectural patterns.
- Prefer the smallest complete and maintainable solution.
- Preserve unrelated functionality and business behavior.
- Do not perform unrelated refactoring or formatting changes.
- Do not introduce unnecessary abstractions or dependencies.
- Do not introduce placeholder implementations, temporary workarounds, or incomplete production code.
- Do not assume that undocumented behavior is intentional or incorrect without examining the relevant context.
- Avoid breaking changes unless explicitly required.
- Preserve existing user changes and do not overwrite unrelated work.

### After Implementation

- Review the complete diff for correctness, consistency, and unintended changes.
- Verify the implementation against the requested requirements and acceptance criteria.
- Check for potential regressions, security risks, and performance issues.
- Run the relevant validation commands.
- Update affected documentation where necessary.
- When the requirements documentation changes, review the changed specifications and their cross-feature dependencies under [Requirements Documentation Standards](#18-requirements-documentation-standards).
- Report the implemented changes, important decisions, assumptions, and validation results.
- Clearly disclose unresolved issues, limitations, and unverified behavior.

## 16. Git and Change Management

- Keep changes focused on the requested task.
- Do not modify unrelated files.
- Do not revert or overwrite existing user changes.
- Do not include generated artifacts, build outputs, temporary files, or sensitive files unless explicitly required and appropriate for version control.
- Preserve backward compatibility unless a breaking change is explicitly required.
- Do not execute destructive Git commands without explicit authorization.
- Do not commit, push, merge, or publish changes unless requested.

## 17. Definition of Done

A task is considered complete when:

- All requested requirements and acceptance criteria are satisfied.
- Applicable global and directory-level engineering standards are followed.
- The implementation is correct, maintainable, and appropriately simple.
- No unexplained magic numbers or magic strings are introduced.
- No unnecessary code duplication, dependencies, or complexity are introduced.
- Existing functionality and business behavior remain unaffected unless explicitly requested.
- Architectural boundaries and data integrity are preserved.
- Relevant edge cases and failure scenarios are handled.
- Relevant security and performance considerations are addressed.
- Required documentation is updated.
- New or changed business behavior is reflected in the affected requirements, and the documentation review required by section 18 is complete.
- Relevant builds, tests, linting, and type checks pass.
- Any remaining limitations, unresolved issues, or unverified behavior are explicitly reported.

## 18. Requirements Documentation Standards

### Scope and Authority

- [`docs/requirement/`](docs/requirement/README.md) is the authoritative source for the project's functional requirements and business rules. Apply this section when writing, updating, or reviewing documents in that directory, including documentation updates made alongside backend or client changes.
- Maintain one living Markdown specification per feature or functional module, using lowercase kebab-case file names. Keep the feature index current and use relative links between specifications.
- Treat approved requirements and decisions as the intended behavior. Use the implementation and other documents as evidence of current behavior. Clearly distinguish confirmed requirements, planned or partial functionality, and unresolved decisions.

### Existing Documentation Conventions

- Read relevant documents in `docs/requirement/` before writing or editing requirements. Match their existing structure, formatting, terminology, and organization. Preserve the format of each document and use the existing index, traceability, and review conventions where applicable.
- Follow the project-wide Spec Kit restriction in section 15. Do not introduce templates, restructure existing requirements into another specification format, or adopt a new documentation methodology.
- Write complete specifications that a developer or agent can implement and verify. Explain the expected outcomes in clear, professional English from the perspective of the users and business. Keep applicable bilingual content aligned. Link the relevant technical contracts for details about interfaces and integrations, and keep implementation choices in their technical documentation.

### Requirement Quality

- Cover the feature overview and scope, actors and user roles, user scenarios and workflows, functional requirements, business rules and constraints, data requirements and entity relationships, validation, authorization and permissions, lifecycle and state transitions, error handling and edge cases, non-functional requirements, dependencies and integrations, and acceptance criteria wherever relevant. Include preconditions, alternative paths, failure outcomes, and measurable success criteria when applicable. Omit sections that do not apply.
- Use unique, stable feature-specific identifiers for user stories, requirements, and acceptance criteria according to the [existing identifier conventions](docs/requirement/README.md#requirement-identifiers). Make requirements observable and testable. Prefer Given–When–Then for scenario-based acceptance criteria. Use **must** for obligations, **should** for recommendations, and **may** for optional behavior.
- Use role matrices, transition tables, or business-oriented diagrams when they clarify behavior. Include measurable criteria where approved targets or thresholds exist.

### Requirement Preservation

- Preserve every existing requirement and its meaning, including each business rule, workflow, validation, permission, constraint, and exceptional scenario. Remove or change a requirement only when the approved change calls for it. Keep existing identifiers and their traceability. Never reuse a retired identifier.
- Record ambiguity, conflicts, and unresolved decisions explicitly. Report differences between approved requirements and current behavior. Resolve them against approved evidence or obtain clarification. Never invent a business decision or assume a value for an undocumented rule.
- Consolidate duplicates only if all conditions, exceptions, and expected outcomes are preserved. Trace the consolidated rule to its sources. Completeness and correctness take priority over brevity.

### Cross-Feature Consistency

- Review related specifications before changing a requirement that affects another module. Use consistent terminology, relationships, business rules, and behavior across specifications.
- Identify shared requirements by their IDs and link to the specification that owns them. Document dependencies and cross-feature interactions explicitly. Update affected specifications together and resolve or document any conflict.

### Documentation Maintenance

1. When working on requirements documentation, identify and read the affected specifications and their linked requirements. Record material ambiguities and conflicts.
2. In the same task, create or update the feature specification and any related specifications affected by the change. Update scenarios, acceptance criteria, rules, permissions, and workflows as needed. Update the feature index when a feature is added, renamed, or removed. Preserve history in version control and update links when approved behavior is retired.
3. Before completing documentation work, compare the updated specifications with the prior requirements and the approved scope. Verify that existing requirements and edge cases are preserved and that identifiers, links, acceptance criteria, and related specifications remain consistent. Report unresolved decisions and validation gaps.

Update requirements whenever user-visible behavior, permissions, restrictions, workflows, or expected outcomes change. Purely technical changes that preserve documented behavior require no requirements update. Maintain all requirements documentation in `docs/requirement/`.

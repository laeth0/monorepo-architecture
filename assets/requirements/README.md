# ProjectName Feature Specifications

ProjectName keeps one living specification per feature in this directory. State here the unit of data isolation, the supported languages, and any domain terms that could be confused with each other, so every specification uses them the same way.

## Feature index

| Feature | Scope |
| --- | --- |
| [Open questions](open-questions.md) | Decision sheet for the project owner: unresolved business questions with options and a recommended default. Answered questions move into their specification. |

Add one row per specification, linking its lowercase kebab-case file name, when the specification is created. Update the row when a feature is renamed or removed.

## How to read a specification

- **Overview and scope** identify the intended business outcome, applicable roles, and activities covered now or in a later phase.
- **User Scenarios & Testing** records independently testable stories, acceptance scenarios, and edge cases.
- **Requirements** records functional behavior, business rules, data definitions, validation, permissions, lifecycle rules, and relevant reporting or failure requirements.
- **Success Criteria** describes observable outcomes. **Dependencies**, **Clarifications**, and **Open Questions** identify shared rules, confirmed decisions, and unresolved policy.

## Requirement identifiers

An identifier has the form `PREFIX-FEATURE-NNN`, for example `FR-INVOICE-003`. An acceptance scenario adds its story number, for example `AC-INVOICE-001-02`. Give each identifier an HTML anchor, such as `<a id="fr-invoice-003"></a>`, so other documents can link to it. Identifiers are stable: keep them when text moves, and never reuse a retired one.

| Prefix | Meaning |
| --- | --- |
| US | User story |
| FR | Functional requirement |
| AC | Acceptance scenario |
| BR | Business rule |
| DR | Data requirement |
| RR | Relationship requirement |
| REP | Reporting requirement |
| VR | Validation requirement |
| NFR | Non-functional requirement |
| FUT | Future requirement |
| SC | Measurable success criterion |
| OQ | Open question |

## Maintenance

Update the affected specification, story outcomes, and cross-feature references whenever approved business behavior changes. Add a dated clarification when a decision changes or supersedes a previous statement, and keep a question open until evidence supports an answer.

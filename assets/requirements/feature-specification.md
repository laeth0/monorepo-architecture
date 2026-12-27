# Feature Specification: Feature Name

**Created** · YYYY-MM-DD

**Status** · Draft

**Input** · The brief, ticket, or conversation this specification came from

## Overview and Scope

What the feature does for the business, what this phase covers, and what is explicitly out of scope. Link the specification that owns any excluded behavior.

## Actors and Permissions

Who may perform each action, on which records, and under which eligibility conditions. Use a role matrix when more than one role is involved. State the isolation rule between tenants when the project has tenants.

## Clarifications

### YYYY-MM-DD

- **Short topic (OQ-FEATURE-001).** The confirmed decision, written so it can be implemented without the original conversation.

## User Scenarios & Testing

### US-FEATURE-001 — Story title (Priority P1)

As a *role*, I want to *action* so that *outcome*.

**Independent Test** · The shortest way to demonstrate this story on its own.

**Acceptance Scenarios**

1. <a id="ac-feature-001-01"></a> **AC-FEATURE-001-01**. Given a starting state, when the actor performs an action, then the observable result.
2. <a id="ac-feature-001-02"></a> **AC-FEATURE-001-02**. Given a rejected condition, when the actor performs the action, then nothing changes and the actor learns what to do next.

### Edge Cases

Invalid input, boundary values, forbidden and cross-tenant access, duplicate and concurrent requests, partial failures, and time-dependent behavior that apply.

## Requirements

### Functional Requirements

- <a id="fr-feature-001"></a> **FR-FEATURE-001**. The system must …

### Business Rules and Validation

- <a id="br-feature-001"></a> **BR-FEATURE-001**. A rule with its limits, defaults, and exceptions.

### Lifecycle and State Transitions

| From | Action or event | To | Conditions |
| --- | --- | --- | --- |

### Key Entities

- **Entity (DR-FEATURE-001)** · What it records and how it relates to other entities, in business terms.

### Non-functional Requirements

- **NFR-FEATURE-001** · A measurable or verifiable constraint, only where an approved target exists.

## Open Questions

- **OQ-FEATURE-001 · Topic.** What is undecided and what it blocks.

## Success Criteria

- **SC-FEATURE-001** · An observable, measurable outcome.

## Dependencies and Integration

Specifications that own shared rules, linked by identifier, and external systems the feature relies on.

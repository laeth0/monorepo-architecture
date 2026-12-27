# Frontend Guidelines

Use these conventions for a React and TypeScript web frontend. Adapt paths, UI primitives, and the example visual identity to the selected client stack and project requirements.

- Use TypeScript with strict type checking.
- Avoid using `any` unless explicitly justified.
- Separate UI components, business logic, API services, hooks, and types.
- Extract complex or reusable stateful logic into custom hooks.
- Avoid unnecessary re-renders and premature optimization.
- Avoid duplicated state and unnecessary `useEffect` usage.
- Centralize API communication instead of duplicating request logic across components.
- Handle loading, error, empty, and success states appropriately.
- Ensure responsive design and accessibility.
- Follow the existing design system and UI conventions.
- Render every control that opens another page as a real link (`Link`, `NavLink`, or a `RowActions` action with `href`) so Ctrl/Cmd+click, middle click, and "Open in new tab" work. Never call `navigate()` from a click handler to open a page; use it only for redirects after an action completes, such as a successful save. Build paths with the helpers in `src/lib/routes.ts` and reuse shared link components such as `BackLink`.
- Give a record's details view and its full create, edit, and renew flows their own routed pages. Reserve `Modal` for short forms and confirmations. Never delete or archive behind a page without a confirmation dialog.
- Never show a raw error to the user. Show a readable, localized message with a next step, using the shared error helpers and Problem Details parsing. Wrap routes in the shared `ErrorBoundary` so an unexpected render failure shows the localized crash screen instead of a blank page.
- If the project has no released versions or consumers that depend on old links, remove obsolete code, routes, and documentation directly. For released behavior, follow the project's compatibility policy.

## Frontend Architecture

Use **Feature-Based Architecture with a Centralized Design System**. Each business feature owns its pages, UI, workflows, and API operations. Application composition connects features and layouts. Shared UI and infrastructure serve multiple features and stay independent of them.

### Target Folder Structure

This tree describes where future work belongs. Create a directory when it has a concrete responsibility and implementation. If an existing frontend uses `src/App.tsx`, `src/index.css`, or `src/theme/` as entry points, use the target locations when relevant work calls for a move, and update imports and configuration together.

```text
frontend/
├── AGENTS.md
├── public/
│   ├── images/
│   ├── fonts/
│   └── icons/
├── docs/
│   └── design-system/
│       ├── README.md
│       ├── colors.md
│       ├── typography.md
│       ├── spacing.md
│       ├── components.md
│       ├── layouts.md
│       └── references/
├── src/
│   ├── app/
│   │   ├── App.tsx
│   │   ├── router.tsx
│   │   └── providers.tsx
│   ├── assets/
│   │   ├── images/
│   │   └── logos/
│   ├── components/
│   │   ├── ui/
│   │   ├── common/
│   │   ├── data-table/
│   │   ├── forms/
│   │   └── feedback/
│   ├── layouts/
│   │   ├── AuthLayout.tsx
│   │   ├── DashboardLayout.tsx
│   │   ├── PublicLayout.tsx
│   │   └── components/
│   ├── features/
│   │   ├── authentication/
│   │   ├── users/
│   │   ├── tenants/
│   │   └── dashboard/
│   ├── hooks/
│   ├── lib/
│   ├── services/
│   │   └── api/
│   ├── providers/
│   ├── styles/
│   │   ├── globals.css
│   │   ├── theme.css
│   │   └── typography.css
│   ├── types/
│   ├── constants/
│   ├── config/
│   ├── dev/
│   │   └── design-system/
│   └── main.tsx
├── index.html
├── components.json
├── package.json
├── package-lock.json
├── tsconfig.json
├── tsconfig.app.json
├── tsconfig.node.json
└── vite.config.ts
```

### Application and Shared Folders

| Path                         | Responsibility                                                                                                                                                                                                                                                                                                                                   |
| ---------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `src/main.tsx`               | Minimal React entry point that mounts the application.                                                                                                                                                                                                                                                                                           |
| `src/app/`                   | Root app, route registration and guards, layout selection, and composition of global providers. Keep feature logic and request handling in their owning modules.                                                                                                                                                                                 |
| `public/`                    | Assets served directly, including images, fonts, and icons that need a public URL.                                                                                                                                                                                                                                                               |
| `src/assets/`                | Images, logos, and other assets imported and processed by Vite. Give each asset one source.                                                                                                                                                                                                                                                      |
| `src/components/ui/`         | Source-managed shadcn/ui primitives styled with semantic tokens. Keep API operations and business permission checks in their owning features.                                                                                                                                                                                                    |
| `src/components/common/`     | Shared application UI composed from primitives, such as a page header, logo, or theme toggle.                                                                                                                                                                                                                                                    |
| `src/components/data-table/` | Strongly typed TanStack Table and shadcn/ui infrastructure for rendering, pagination, sorting, filtering, selection, and responsive loading and empty states. Support server-side operations when the API requires them. Keep business columns and row actions inside their feature.                                                             |
| `src/components/forms/`      | Shared accessible field presentation, labels, required indicators, and validation messages. Add wrappers when they provide reusable behavior.                                                                                                                                                                                                    |
| `src/components/feedback/`   | Shared loading, empty, error, retry, and confirmation patterns. Use the single themed Sonner toaster for notifications.                                                                                                                                                                                                                          |
| `src/layouts/`               | Reusable shells. `AuthLayout` serves authentication pages, `DashboardLayout` supplies authenticated navigation and structure, and `PublicLayout` serves public pages. Keep headers, sidebars, and footers in `layouts/components/`. Use a shared authentication contract for navigation visibility and rely on backend authorization for access. |
| `src/hooks/`                 | React hooks usable independently of a business feature.                                                                                                                                                                                                                                                                                          |
| `src/lib/`                   | Low-level shared utilities, including shadcn/ui's `cn` helper. Keep utilities independent of React state and feature requests.                                                                                                                                                                                                                   |
| `src/services/api/`          | Shared HTTP client, request headers and cancellation, authentication integration, and normalized HTTP errors. Feature endpoint functions live with their feature.                                                                                                                                                                                |
| `src/providers/`             | Implementations of application-wide providers, such as theme. Compose them in `app/providers.tsx`.                                                                                                                                                                                                                                               |
| `src/styles/`                | Shared styles and semantic tokens. See the Design System section below.                                                                                                                                                                                                                                                                          |
| `src/types/`                 | Types shared across features, such as pagination. Keep API-specific shared types with their consumer where practical.                                                                                                                                                                                                                            |
| `src/constants/`             | Application-wide fixed values, such as application metadata. Keep each value with its owner.                                                                                                                                                                                                                                                     |
| `src/config/`                | Central access to build-time environment configuration, including the API base URL. Validate required settings where appropriate and treat exposed values as public.                                                                                                                                                                             |
| `src/dev/design-system/`     | Development-only showcase of the actual shared components in both themes. Use mock data, exclude the route from production, and keep showcase code out of production bundles.                                                                                                                                                                    |
| `docs/design-system/`        | Design guidance and approved visual references. Keep it synchronized with the implementation.                                                                                                                                                                                                                                                    |

### Feature Ownership

Place business functionality under `src/features/<feature-name>/`. A feature owns its presentation, API contracts and calls, and workflow coordination. Use these subdirectories as needed.

| Directory     | Responsibility                                                                                                                                                          |
| ------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `api/`        | Typed request and response operations built on the shared HTTP client. Leave navigation and notifications to the caller.                                                |
| `components/` | Business-specific forms, tables, column definitions, filters, dialogs, and row actions.                                                                                 |
| `hooks/`      | Data loading, mutations, and coordination of feature workflows and state.                                                                                               |
| `pages/`      | Route-level composition. Connect components to feature hooks and present loading, empty, error, and success states where applicable. Keep route registration in `app/`. |
| `schemas/`    | Feature-owned runtime validation for inputs. Follow the established validation approach and preserve backend validation.                                                |
| `types/`      | Feature-owned DTOs, models, and parameter types. Promote a type to shared ownership when multiple features depend on the same contract.                                 |
| `providers/`  | Feature-specific Context providers, such as the authentication provider.                                                                                                |
| `utils/`      | Focused feature helpers.                                                                                                                                                |
| `constants/`  | Fixed values specific to the feature.                                                                                                                                   |

Example file placement for Users and Authentication

```text
features/
├── users/
│   ├── api/users.api.ts
│   ├── components/
│   │   ├── UsersTable.tsx
│   │   ├── UsersTableColumns.tsx
│   │   ├── UsersFilters.tsx
│   │   ├── CreateEmployeeDialog.tsx
│   │   └── UserDetails.tsx
│   ├── hooks/
│   │   ├── useUsers.ts
│   │   ├── useCreateEmployee.ts
│   │   └── useUpdateUsername.ts
│   ├── pages/
│   │   ├── UsersPage.tsx
│   │   ├── UserDetailsPage.tsx
│   │   └── UserEditPage.tsx
│   ├── schemas/
│   │   ├── create-employee.schema.ts
│   │   └── update-username.schema.ts
│   └── types/user.types.ts
└── authentication/
    ├── api/auth.api.ts
    ├── components/LoginForm.tsx
    ├── hooks/useAuth.ts
    ├── pages/LoginPage.tsx
    ├── providers/AuthProvider.tsx
    ├── schemas/login.schema.ts
    └── types/auth.types.ts
```

### Dependency Direction

```text
App → Features, Layouts, Shared Providers
Features → Shared Components, Hooks, API, Libraries, Configuration, Types
Layouts → Shared Components and Shared Authentication Contract
Shared Components → UI Primitives and Shared Utilities
UI Primitives → Design Tokens
Shared API → Configuration and Backend
```

- Shared modules must stay independent of feature internals. Keep layouts reusable and keep business logic out of UI primitives.
- Use application composition or an explicit public contract when features integrate. Avoid internal cross-feature imports, circular dependencies, and broad barrel exports that obscure ownership.
- Check existing shadcn/ui primitives and shared components first. Keep new UI with its feature until it serves genuine reuse or an established application-wide presentation pattern.

### Naming, State, and API Conventions

- Use lowercase or kebab-case directory names, PascalCase for custom component files, the existing lowercase shadcn/ui filenames, and camelCase functions and variables. Use the `use` prefix for hooks. Examples include `UsersPage.tsx`, `useUsers.ts`, `users.api.ts`, `user.types.ts`, and `api-client.ts`.
- Use `@/` for cross-directory imports and readable relative imports for closely related files. Prefer one primary responsibility per file and colocate small helpers and types with their owner.
- Use local state for component interactions, feature hooks for workflows, and Context for genuinely shared state. Keep server state distinct from temporary UI state and keep theme and authentication state centralized. Preserve React Compiler and justify new state or data-fetching dependencies with a concrete need.
- Reuse one API client and parse ASP.NET Core Problem Details centrally, preserving field errors and handling unauthorized and forbidden responses consistently. Accept standard Problem Details without a custom `code` field.
- When refresh is needed, coordinate concurrent requests centrally, bound refresh attempts, and retry non-idempotent requests only with an explicit safe policy.
- Follow the approved backend authentication and tenant-access contract, including the login, access and refresh handling, current-user retrieval, and logout behavior required by the project. Follow the approved cookie and CSRF strategy. Keep tokens out of persistent browser storage. Confirm whether public registration or user-facing session management is in scope before implementing either.

### Future Feature Workflow

1. Read the applicable `AGENTS.md` files, business requirements, backend API contracts, and available design-system guidance.
2. Identify the owning feature and reuse existing primitives and shared components. Add folders only when needed.
3. Keep implementation and validation within the owning feature, use the shared API and authentication integration, and follow the naming and dependency rules above.
4. Verify relevant loading, empty, error, and success states, permissions, both themes, responsive layouts, and accessibility.
5. Run the frontend build, lint, and relevant tests. Review the diff for unintended changes and update affected documentation.

## Environment Variable Synchronization

- Always keep `frontend/.env` synchronized with `frontend/.env.example`.
- Whenever an environment variable is added, renamed, or removed, update both files accordingly.
- Ensure that every variable defined in `.env.example` exists in `.env`.
- Preserve existing environment-specific values and secrets when synchronizing the files.
- Use placeholder values in `.env.example` and never expose sensitive information.
- Ensure `.env` remains excluded from version control.

Before completing any task involving environment configuration, verify that no required environment variables are missing.

## Theme Support

- Support three user-selectable modes across the website: Light, Dark, and System. Default to System when no preference has been saved.
- In System mode, follow the device's `prefers-color-scheme` setting and respond to changes while the page is open. Persist the user's selected mode across visits.
- Apply the resolved mode to `<html data-theme>` before first paint. Use the shared theme provider, hook, and toggle across the frontend.

## Design System

- Use Tailwind CSS with semantic tokens and source-managed shadcn/ui primitives in `src/components/ui`. In the target structure, `styles/globals.css` owns Tailwind imports and base styles, `styles/theme.css` owns brand colors, theme values, radii, shadows, and token mappings, and `styles/typography.css` owns font and type styles. Keep `components.json` aligned with the active Tailwind stylesheet.
- Use TanStack Table for table behavior and Sonner for toasts. Mount the shared themed toaster once at the application root.
- Use semantic utilities in components. Pair foreground tokens with their intended backgrounds, use `input` for control boundaries and `ring` for keyboard focus, and check contrast in both themes.
- Use the shared `SearchableSelect` for searchable record fields and filters. Keep record queries and selection rules within their features.
- Example typography, to replace with the project's approved fonts: use self-hosted Readex Pro for Arabic body text, headings, controls, and notifications. The font follows the application's active language, and English uses the existing font stacks. The WOFF2 subsets and SIL Open Font License are in `public/fonts/readex-pro/`.

Example brand colors. Use the project's approved palette for these semantic roles.

| Token            | Value     |
| ---------------- | --------- |
| `--brand-forest` | `#193C35` |
| `--brand-bronze` | `#B18A59` |
| `--brand-sand`   | `#E8E0D1` |

Example theme colors

| Token                  | Light     | Dark      |
| ---------------------- | --------- | --------- |
| `--background`         | `#F7F6F1` | `#151C19` |
| `--sidebar`            | `#193C35` | `#111915` |
| `--surface`            | `#FFFFFF` | `#1E2924` |
| `--surface-elevated`   | `#F0EEE7` | `#26332D` |
| `--primary`            | `#193C35` | `#789889` |
| `--primary-foreground` | `#FFFFFF` | `#14231D` |
| `--text-primary`       | `#303A36` | `#F1EEE6` |
| `--text-secondary`     | `#68746D` | `#B3B9AF` |
| `--border`             | `#E8E0D1` | `#35443B` |
| `--accent`             | `#B18A59` | `#D0AD78` |

- Use `text-secondary` on the page background or standard surface. Use `muted-foreground` for secondary text on elevated surfaces. Pair the bronze accent with `accent-foreground`.

### UI Dimensions

- Use the compact spacing, typography, container widths, and radii defined in `src/index.css` as the standard UI Kit dimensions. Reuse shared components and tokens for new pages.
- Use actual component dimensions and viewport sizing for full-height regions. Keep touch controls at least 44 CSS pixels and verify overlay positioning at narrow widths.

### Design System Documentation

| Path under `docs/design-system/` | Responsibility                                                                                            |
| -------------------------------- | --------------------------------------------------------------------------------------------------------- |
| `README.md`                      | Visual identity, principles, and navigation to guidance.                                                  |
| `colors.md`                      | Brand palette, themes, semantic roles, and contrast guidance.                                             |
| `typography.md`                  | Font families, sizes, weights, and hierarchy.                                                             |
| `spacing.md`                     | Spacing, padding, gaps, borders, and corner radii.                                                        |
| `components.md`                  | Appearance and behavior of standard controls, forms, tables, dialogs, notifications, and feedback states. |
| `layouts.md`                     | Shared shells, navigation, and responsive patterns.                                                       |
| `references/`                    | Approved screenshots and visual references.                                                               |

Keep executable tokens in CSS and keep documented values synchronized. When a showcase is needed, use `src/dev/design-system/DesignSystemPage.tsx` with focused previews in `sections/` for colors, typography, controls, forms, tables, dialogs, notifications, and status states.

## 5. Security

- Never expose secrets or sensitive data in source code, logs, or frontend bundles.
- Validate and sanitize untrusted input where appropriate.
- Follow secure coding practices and OWASP recommendations.
- Never rely exclusively on frontend validation or authorization.
- Keep raw internal record IDs out of user-facing text, accessibility labels, and fallback display values. Use readable names or localized placeholders. Use internal IDs for routing and API requests, and enforce record access on the backend.
- Apply the principle of least privilege.
- Return safe error messages without exposing internal implementation details.

## 7. Error Handling

- Never silently swallow exceptions.
- Handle errors at the appropriate architectural boundary.
- Avoid generic exception handling unless justified.
- Consider edge cases, invalid inputs, and failure scenarios.
- Provide meaningful and actionable error messages.

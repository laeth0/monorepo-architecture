# Web frontend architecture

Read this before scaffolding or changing a web client. It covers a React and TypeScript single-page application that talks to the API in the [backend reference](backend.md). The rules to copy into the new repository are in [frontend AGENTS.md](../assets/frontend/AGENTS.md). This reference explains how they fit together and records what a working implementation does beyond them.

Three labels are used here:

- **Required** — a rule in the bundled `AGENTS.md` files. Follow it.
- **Pattern** — what the reference implementation does consistently. Follow it unless the project has a reason not to.
- **Example** — a domain feature, palette, font, or language pair. Replace it with the project's own.

## Contents

- [Stack](#stack)
- [Folder structure and ownership](#folder-structure-and-ownership)
- [Dependency direction, naming, and imports](#dependency-direction-naming-and-imports)
- [Representative feature](#representative-feature)
- [One request, end to end](#one-request-end-to-end)
- [Routing and navigation](#routing-and-navigation)
- [API client and server state](#api-client-and-server-state)
- [Authentication state and token refresh](#authentication-state-and-token-refresh)
- [Forms, errors, and screen states](#forms-errors-and-screen-states)
- [Localization and right-to-left layout](#localization-and-right-to-left-layout)
- [Design system](#design-system)
- [Environment, Docker, and reaching the API](#environment-docker-and-reaching-the-api)
- [Commands and verification](#commands-and-verification)
- [What transfers to a mobile client](#what-transfers-to-a-mobile-client)
- [Known pitfalls](#known-pitfalls)
- [Where documented rules and the reference code differ](#where-documented-rules-and-the-reference-code-differ)
- [Templates](#templates)

## Stack

Use the latest stable versions that are compatible with each other.

| Concern | Choice | Why |
| --- | --- | --- |
| UI and build | React, TypeScript, Vite, React Compiler through its Babel plugin | Type-checked components; the compiler handles most memoization. |
| Routing | React Router (`BrowserRouter`, `Routes`) | Real URLs for every page, lazy-loaded per route. |
| Server state | TanStack Query | Caching, cancellation, and invalidation without hand-written effects. |
| HTTP | Axios, one instance | One place for headers, timeouts, and error normalization. |
| Runtime validation | Zod, for both API responses and forms | A changed contract fails at the boundary instead of deep in a component. |
| Forms | React Hook Form with `@hookform/resolvers/zod` | One schema drives validation and types. |
| Tables | TanStack Table behind shared markup | Features own columns; shared code owns rendering. |
| Styling | Tailwind CSS with semantic tokens; shadcn/ui primitives copied into the repository; `lucide-react` icons; Sonner toasts | Primitives stay editable and themeable. |
| Quality | ESLint flat config with `simple-import-sort` and React Hooks rules; Prettier | Import order and formatting are not review topics. |

TypeScript 6 and later enable `strict` by default. The bundled `tsconfig.app.json` also states it, so an older compiler behaves the same way.

No `package.json` is bundled, so that a new project resolves current versions. The templates and their configuration need these packages:

```sh
npm install react react-dom react-router-dom @tanstack/react-query @tanstack/react-table axios zod react-hook-form @hookform/resolvers sonner lucide-react
npm install -D typescript vite @vitejs/plugin-react @rolldown/plugin-babel @babel/core @types/babel__core babel-plugin-react-compiler tailwindcss @tailwindcss/vite eslint @eslint/js typescript-eslint eslint-plugin-react-hooks eslint-plugin-react-refresh eslint-plugin-simple-import-sort globals prettier @types/node @types/react @types/react-dom
```

Define the scripts `dev` (`vite`), `build` (`tsc -b && vite build`), `lint` (`eslint .`), and `format` (`prettier --write .`). Commit `package-lock.json`, which the `Dockerfile` installs from. `src/main.tsx`, `src/index.css`, and `public/favicon.svg` are the project's own files.

## Folder structure and ownership

**Required.** The [target layout in frontend AGENTS.md](../assets/frontend/AGENTS.md#target-folder-structure) says where new code belongs, with a responsibility table for every folder. Create a folder when it has something to hold.

**Pattern.** The observed tree of a working implementation:

```text
frontend/
├── index.html              pre-paint theme script
├── vite.config.ts          "@" alias, React Compiler, /api proxy
├── public/                 favicon, self-hosted fonts and their licenses
└── src/
    ├── main.tsx            mounts App, imports the global stylesheet
    ├── index.css           Tailwind imports, tokens for both themes, base styles
    ├── app/                App, providers, router, route guard, crash and not-found screens
    ├── features/<feature>/ api/ components/ hooks/ pages/ schemas/ <feature>-messages.ts
    ├── layouts/            AuthLayout, DashboardLayout, PublicLayout; components/ for header and sidebar
    ├── components/         ui/ common/ data-table/ forms/ feedback/
    ├── theme/              theme context and provider
    ├── hooks/              theme, paginated picker, URL-driven details
    ├── lib/                route paths, language, small pure utilities
    ├── services/api/       HTTP client and retry policy
    ├── assets/images/      images processed by the build
    └── styles/             font faces
```

The two differ. A new project follows the required layout; an existing one moves toward it when related work touches those files.

| Concern | Required layout | Observed |
| --- | --- | --- |
| Global styles | `styles/globals.css`, `theme.css`, `typography.css` | `index.css` plus a font stylesheet |
| Theme provider | `providers/` | `theme/` |
| Design documentation and showcase | `docs/design-system/`, `src/dev/design-system/` | Not created |
| `types/`, `constants/`, `config/` | Create when concrete | Not created; DTO types sit beside the API functions that parse them |
| Message catalogs | Not mentioned | `<feature>-messages.ts` in every feature that shows text |
| Large sub-area of a feature | Not mentioned | A folder inside the feature, such as `companies/contracts/` |

The bundled templates already use `providers/`. Add a message catalog per feature from the start.

### Who owns what

| Folder | Owns | Must not contain |
| --- | --- | --- |
| `app/` | Composition: providers, route registration, guards, layout selection | Feature logic or request code |
| `features/<name>/` | Pages, business components, hooks, schemas, endpoint functions, and messages for one capability | Another feature's internals |
| `layouts/` | Shells and navigation | Business workflows |
| `components/` | UI reused by several features | Endpoint calls or permission decisions |
| `hooks/`, `lib/` | React hooks and pure utilities usable without a feature | Feature requests |
| `services/api/` | The HTTP client, cancellation, normalized errors | Endpoint functions |

## Dependency direction, naming, and imports

**Required.**

```text
App → Features, Layouts, Shared Providers
Features → Shared Components, Hooks, API, Libraries, Configuration, Types
Layouts → Shared Components and Shared Authentication Contract
Shared Components → UI Primitives and Shared Utilities
UI Primitives → Design Tokens
Shared API → Configuration and Backend
```

Features integrate through application composition or an explicit public contract. Avoid internal cross-feature imports, circular dependencies, and broad barrel files.

**Pattern.** Shared folders (`components`, `hooks`, `lib`, `services`, `theme`) import no feature, and there are no barrel files. The authentication feature acts as the shared authentication contract: most features call its `withAuthenticatedRequest` and take its account type, and layouts import it too. Features also import each other directly, mostly another feature's query keys to invalidate caches after a write. See [the differences](#where-documented-rules-and-the-reference-code-differ) before extending that.

| Kind | Name | Example |
| --- | --- | --- |
| Folder | lowercase or kebab-case | `leasing-contracts/` |
| Page and component | PascalCase file; pages use a default export for lazy loading, components a named export | `UnitEditPage.tsx` |
| shadcn/ui primitive | lowercase or kebab-case | `searchable-select.tsx` |
| Feature hook | camelCase with `use` | `useUnitSave.ts` |
| Shared hook | kebab-case with `use-` | `use-theme.ts` |
| Endpoint functions, query definitions | `<resource>.api.ts`, `<resource>-queries.ts` | `units.api.ts`, `unit-queries.ts` |
| Form schema, messages | `<name>-form.schema.ts`, `<feature>-messages.ts` | `unit-form.schema.ts` |

Import across folders with `@/`, and use relative paths inside one feature. Use `import type` for type-only imports (`verbatimModuleSyntax` requires it). Prettier runs without semicolons and with single quotes.

## Representative feature

An **example** real estate feature with list, details, create, edit, and delete:

```text
features/units/
├── api/
│   ├── units.api.ts             Zod response schemas, DTO types, one function per endpoint
│   └── unit-queries.ts          Query keys scoped by account, and queryOptions factories
├── components/
│   ├── UnitResults.tsx          Loading, error, empty, and results states of the list
│   ├── UnitTable.tsx            Business columns and row actions on the shared DataTable
│   ├── UnitFilterSelects.tsx    Filters that only this list has
│   ├── UnitBuildingSelect.tsx   Picks the parent record
│   ├── UnitEditor.tsx           Form plus image editor, shared by the create and edit pages
│   ├── UnitForm.tsx             Fields and their validation messages
│   ├── UnitDetails.tsx          Read-only presentation
│   └── UnitDeleteDialog.tsx     Destructive action behind a confirmation
├── hooks/
│   └── useUnitSave.ts           Create or update, duplicate protection, invalidation, toast
├── pages/
│   ├── UnitsPage.tsx            Route composition for the list
│   ├── UnitCreatePage.tsx       Route composition for creation
│   ├── UnitDetailsPage.tsx      Route composition for details
│   └── UnitEditPage.tsx         Loads fresh details, then renders the editor
├── schemas/
│   └── unit-form.schema.ts      Form validation that needs the active language
├── unit-messages.ts             Arabic and English text and the error-to-message helper
└── unit-record-options.ts       Small helper shared by the pickers
```

Endpoint functions, types, and messages live here because they change when Unit behavior changes. `DataTable`, `Modal`, `EditPageLayout`, and `ErrorMessage` live in `components/` because other features use them unchanged.

A feature with few fields can be smaller: the `customers` feature has no `hooks/` folder and creates, edits, and shows records in a dialog opened from its one page.

## One request, end to end

**Read — opening the list.**

1. `app/router.tsx` lazy-loads `UnitsPage` inside the guarded admin layout.
2. The page holds search, filter, and page state, and calls `useQuery(unitListOptions(account, query))`.
3. `unit-queries.ts` builds a key containing the account and tenant IDs and passes the query's `AbortSignal` on.
4. `listUnits` in `units.api.ts` calls `withAuthenticatedRequest(..., { retryUnauthorized: true })`, which supplies a current access token.
5. `apiClient` sends `GET /api/units` with `Accept-Language`.
6. The response is parsed with the page schema, and `UnitResults` renders loading, error, empty, or rows.

**Write — saving an edit.**

1. `/admin/units/:unitId/edit` renders `UnitEditPage`, which sets the document title, moves focus to the heading, and refetches details with `refetchOnMount: 'always'` so the form never starts from stale data.
2. `UnitEditor` renders `UnitForm`, which uses `useForm` with `zodResolver(unitFormSchema(language, ...))`.
3. On submit, `useUnitSave` guards against a second in-flight save and calls `updateUnit`.
4. `updateUnit` sends `PUT /api/units/{id}`, or `/with-images` as multipart with a longer timeout and upload progress.
5. On success the hook removes the cached details, invalidates this and dependent feature keys, shows a localized toast, and the page navigates back to the list.
6. On failure the form shows the localized message and keeps the user's input.

The matching server side of both flows is in [application patterns](application-patterns.md#follow-a-request-through-the-layers).

## Routing and navigation

- **Pattern.** `lib/routes.ts` holds every path: `...Path` constants, `...Route` patterns with `:id` parameters, and builder functions that apply `encodeURIComponent`. Builders also carry filters that should survive moving between pages.
- **Pattern.** Each page is `lazy()`-loaded under one `Suspense` fallback with `role="status"`, inside an `ErrorBoundary` whose `resetKey` is the path, so a failed render or chunk load shows a localized recovery screen and navigation clears it.
- **Pattern.** A guard component is a layout route: it confirms the session with the server, shows a verifying state, and redirects to login with the reason. Role guards nest beneath it and pass the account through `Outlet` context. Guards only shape the interface; the backend authorizes every request.
- **Pattern.** `PublicLayout` serves landing, login, and not-found pages. `DashboardLayout` provides the sidebar, a mobile drawer built on `<dialog>`, and a skip link.
- **Required.** Anything that opens a page is a real link (`Link`, `NavLink`, or a row action with `href`), so open-in-new-tab gestures work. Use `navigate()` only for redirects after an action succeeds.
- **Required.** A record's details view and its full create, edit, and renew flows have their own routed pages. Dialogs (`Modal`) are for short forms and confirmations. Never delete or archive without a confirmation dialog.
- **Pattern.** When a dialog shows details, the record ID goes in the query string (`?details=<id>`), so the view can be linked and closed with history intact.

## API client and server state

Copy [api-client.ts](../assets/frontend/src/services/api/api-client.ts) and [retry-policy.ts](../assets/frontend/src/services/api/retry-policy.ts).

- One Axios instance with `baseURL: '/api'`, a finite timeout, and cookies enabled. It refuses to run outside a secure context.
- Every failure becomes an `ApiError` with `status`, response language, and parsed Problem Details. The raw Axios error is discarded because its request configuration can contain credentials.
- Endpoint functions live in their feature and parse every response with Zod.
- Query keys start with the feature name, account ID, and tenant ID, so one user's cache is never shown to another.
- Paginated lists use `keepPreviousData`. The global retry policy does not repeat 4xx responses; feature queries for records set `retry: false`.
- A mutation invalidates its own keys and those of features that display the changed data, then reports success with a toast.
- Protect writes against duplication: disable controls while pending, guard with an in-flight ref where a double submit is possible, and send an `Idempotency-Key` created once per form instance for creates that upload or are expensive to repeat.
- Protect against stale writes by sending the version or original values the form started from. See [concurrency on the server](application-patterns.md#protect-concurrent-and-repeated-writes).

## Authentication state and token refresh

Use this when the backend owns sign-in, together with the [login and security guide](login-security.md). Copy [auth.api.ts](../assets/frontend/src/features/authentication/api/auth.api.ts), [auth-session.ts](../assets/frontend/src/features/authentication/api/auth-session.ts), [useAuth.ts](../assets/frontend/src/features/authentication/hooks/useAuth.ts), and [login.schema.ts](../assets/frontend/src/features/authentication/schemas/login.schema.ts). The client header name must match the one the backend requires.

- The access token lives in module memory. The refresh token is an `HttpOnly` cookie that scripts cannot read.
- `navigator.locks` serializes refresh, sign-in, and sign-out across tabs, so a one-time refresh token is never presented twice.
- Only a non-secret session revision goes to `localStorage`; a `storage` event makes other tabs reload the session.
- A refresh whose outcome is unknown (network failure or 5xx) requires signing in again instead of replaying.
- Only reads pass `retryUnauthorized`, so writes are not silently repeated after a 401.
- `useAuth` exposes the server-verified current user as a query and keeps the password out of query and mutation caches.

## Forms, errors, and screen states

- **Pattern.** A schema is a function of the language (`unitFormSchema(language)`) so messages are localized; the login schema returns message keys instead, which the form translates.
- **Pattern.** Field limits mirror the backend's. The server remains the authority.
- **Pattern.** Forms set `noValidate`, mark invalid fields with `aria-invalid` and `aria-describedby`, disable a `fieldset` while saving, and share `FormActions`.
- **Required.** Never show a raw error. Each feature maps `ApiError` to its own localized text. Use the server's `detail` or field errors only when the response language matches the interface:

```ts
export function invoiceErrorMessage(error: unknown, language: Language, fallback: string) {
  if (!(error instanceof ApiError)) return fallback
  const labels = invoiceMessages[language]
  const localized = error.language?.split('-')[0] === language
  if (error.status === 401) return labels.sessionEnded
  if (error.status === 403) return labels.forbidden
  if (error.status === 404) return labels.notFound
  if (error.status === 409 && localized) return error.problem?.detail ?? fallback
  if (error.status === 400) {
    const serverMessage =
      Object.values(error.problem?.errors ?? {}).flat()[0] ?? error.problem?.detail
    return (localized && serverMessage) || labels.invalid
  }
  return fallback
}
```

Cover every state a screen can be in, using [ErrorMessage.tsx](../assets/frontend/src/components/feedback/ErrorMessage.tsx) and [ErrorBoundary.tsx](../assets/frontend/src/components/feedback/ErrorBoundary.tsx):

| State | Presentation |
| --- | --- |
| Loading | Text with `role="status"`; the container sets `aria-busy` while refetching |
| Error | `ErrorMessage` (`role="alert"`) with a retry action |
| Empty | Says nothing exists yet and offers the create action |
| No match | Says the search or filter found nothing and offers to clear it |
| Success | Localized toast through the single themed toaster |
| Render crash | Error boundary with retry and reload |

## Localization and right-to-left layout

**Required.** Every user-facing string exists in each supported language, with right-to-left layout for right-to-left languages. Arabic and English are the **example** pair.

**Pattern.** No localization library is used:

- A `Language` union and the preference logic live in [language.ts](../assets/frontend/src/lib/language.ts): the saved choice, then `navigator.languages`, then a fallback.
- Each feature exports `{ en: {...}, ar: {...} }` in `<feature>-messages.ts`. TypeScript then reports a missing key in either language.
- `App` owns the language, sets `<html lang>` and `dir`, and passes `language` as a prop through the router to pages. The API client reads it from the document for `Accept-Language`.
- Use logical utilities (`ms-`, `me-`, `ps-`, `pe-`, `text-start`, `end-0`) and mirror directional icons with `rtl:rotate-180`.
- Wrap user-entered values in `<bdi>`. Use `dir="auto"` for names and `dir="ltr"` for emails, phone numbers, and credentials.
- Format numbers and dates with `Intl` and the active language. Format date-only values in UTC so the calendar day does not shift.

## Design system

**Required.** Components use semantic tokens, never raw brand colors. Offer Light, Dark, and System themes with System as the default. Document the system under `docs/design-system/`. The full rules and an **example** palette are in [frontend AGENTS.md](../assets/frontend/AGENTS.md#design-system).

| Layer | Where | Contents |
| --- | --- | --- |
| Tokens | global or theme stylesheet | `:root` and `[data-theme='dark']` values, mapped to utilities with `@theme inline`; `@custom-variant dark` |
| Primitives | `components/ui/` | Button, input, table, modal, selects, toaster |
| Shared patterns | `components/common`, `data-table`, `forms`, `feedback` | Page headers, back link, status badge, pagination, search field, row actions, error states |
| Typography | `public/fonts/`, typography stylesheet | Self-hosted fonts with their licenses; the family can change with the language |

- **Theme.** A script in [index.html](../assets/frontend/index.html) sets `data-theme` before first paint. [theme-provider.tsx](../assets/frontend/src/providers/theme-provider.tsx), [theme-context.ts](../assets/frontend/src/providers/theme-context.ts), and [use-theme.ts](../assets/frontend/src/hooks/use-theme.ts) keep it current and follow system changes. The script and provider must use the same storage key.
- **Responsive.** Layout changes at named breakpoints, full-height regions use `min-h-dvh`, navigation becomes a drawer on narrow screens, wide tables pin the actions column, and touch targets are at least 44 CSS pixels under a coarse pointer.
- **Accessibility.** Skip link, focus moved to the page heading after navigation, focus restored when a dialog closes, `aria-label` on tables and icon-only controls, `aria-sort` on the sorted column, `role="status"` and `role="alert"` for changes, and animation only under `prefers-reduced-motion: no-preference`.

## Environment, Docker, and reaching the API

- The browser calls relative `/api/` URLs, so the app and API share an origin and the refresh cookie stays same-site. In development, [vite.config.ts](../assets/frontend/vite.config.ts) proxies them to `API_PROXY_TARGET`, which it requires to be an HTTPS origin. The variable has no `VITE_` prefix, so it never reaches the bundle.
- `VITE_` variables are compiled into the bundle and are public. **Required:** read them in one place (`src/config/`), keep `.env` and `.env.example` in step, and ignore `.env`.
- Copy [env.example.template](../assets/frontend/env.example.template) to `frontend/.env.example`, [gitignore.template](../assets/frontend/gitignore.template) to `frontend/.gitignore`, and [dockerignore.template](../assets/frontend/dockerignore.template) to `frontend/.dockerignore`.
- The bundled [Dockerfile](../assets/frontend/Dockerfile) runs the **development server** for the local Compose stack. Compose supplies `API_PROXY_TARGET` and the local certificate through `NODE_EXTRA_CA_CERTS`.
- For a deployment, build static files with `npm run build`, serve them over HTTPS, route same-origin `/api/` to the API, and serve `index.html` for unknown paths. Plan that image or hosting separately; no production frontend image is bundled.

## Commands and verification

Run from `frontend/`: `npm ci`, `npm run dev`, `npm run build` (runs `tsc -b`, then Vite), `npm run lint`, `npm run lint:fix`, `npm run format`, and `npm run preview`.

The reference implementation has **no frontend test runner**. Build and lint are the automated checks. Report behavior as unverified unless it was exercised in a browser, and ask before adding a test framework. When verifying in a browser, cover both languages, both themes, a narrow viewport, keyboard-only use, and each screen state, against a disposable database and separate ports so existing local data is untouched.

## What transfers to a mobile client

| Transfers to any client | Specific to the web stack above |
| --- | --- |
| Feature ownership and one-way dependencies toward shared code | React Router, Vite, lazy chunks, SPA fallback |
| One API client with normalized Problem Details errors | Axios interceptors and secure-context checks |
| Validating responses at the boundary | Zod and React Hook Form specifically |
| Central authentication state, single-flight refresh, no replay after an unknown outcome | Cookie, `navigator.locks`, `localStorage` events |
| Query keys scoped by account and tenant | TanStack Query specifically |
| Loading, empty, error, and success states | ARIA attributes (use the platform's accessibility API) |
| Message catalogs per feature, right-to-left support, semantic tokens, themes | CSS logical utilities, `data-theme`, `<dialog>` |

A mobile client keeps credentials in the platform's secure storage. The reference API delivers the refresh token only as a cookie, so confirm how a native client will hold and send it before building sign-in. See [client compatibility](login-security.md#confirm-the-flow-for-non-browser-clients).

## Known pitfalls

- With the React Compiler, read React Hook Form errors during render (`const { errors } = form.formState`) before mapping over fields; reading mutable form state indirectly can cache stale field elements.
- Put a language-specific font-token override in the same CSS cascade layer as the default token, or the unlayered rule wins.
- Nested native dialogs send their `cancel` event to the parent too. Handle it only when `event.target === event.currentTarget`.
- Keep credential inputs left-to-right in every language, and reserve padding on the side where the visibility button sits.
- Size custom links with the touch-target token; a compact spacing utility can fall below 44 pixels.
- Time-dependent screens derive from one page clock and refetch when a boundary passes or the page resumes.

## Where documented rules and the reference code differ

Do not settle these silently. When the choice affects the new project, ask the user and record the answer in its `AGENTS.md`.

| Documented rule | Reference code | Recommended default |
| --- | --- | --- |
| Details, create, and edit have routed pages; dialogs are for short forms | Records with a few fields (customers, buildings, company form) do all three in dialogs; richer records use pages | Follow the rule; allow a dialog only for a record the user agrees is small |
| Features integrate through composition or an explicit public contract | Features import each other's query keys and some components directly | Treat authentication's API, hook, and account type as public; ask before adding other direct imports |
| Build-time settings are read through `src/config/` | One feature reads `import.meta.env` itself | Follow the rule |
| Functions and hooks use camelCase names, with `useUsers.ts` as the file example | Shared hook files and one shared component use kebab-case | camelCase inside features; keep one style for shared files |

## Templates

Copy each file to the same path under `frontend/`, rename `ProjectName` and the `app.` storage keys, and merge with existing files instead of overwriting them.

| Template | Destination |
| --- | --- |
| [index.html](../assets/frontend/index.html), [vite.config.ts](../assets/frontend/vite.config.ts), [eslint.config.js](../assets/frontend/eslint.config.js) | `frontend/` |
| [tsconfig.json](../assets/frontend/tsconfig.json), [tsconfig.app.json](../assets/frontend/tsconfig.app.json), [tsconfig.node.json](../assets/frontend/tsconfig.node.json) | `frontend/` |
| [prettierrc.json.template](../assets/frontend/prettierrc.json.template) | `frontend/.prettierrc.json` |
| [env.example.template](../assets/frontend/env.example.template), [gitignore.template](../assets/frontend/gitignore.template), [dockerignore.template](../assets/frontend/dockerignore.template) | `frontend/.env.example`, `.gitignore`, `.dockerignore` |
| [Dockerfile](../assets/frontend/Dockerfile) | `frontend/Dockerfile` |
| [api-client.ts](../assets/frontend/src/services/api/api-client.ts), [retry-policy.ts](../assets/frontend/src/services/api/retry-policy.ts) | `frontend/src/services/api/` |
| [auth.api.ts](../assets/frontend/src/features/authentication/api/auth.api.ts), [auth-session.ts](../assets/frontend/src/features/authentication/api/auth-session.ts) | `frontend/src/features/authentication/api/` |
| [useAuth.ts](../assets/frontend/src/features/authentication/hooks/useAuth.ts), [login.schema.ts](../assets/frontend/src/features/authentication/schemas/login.schema.ts) | the matching `hooks/` and `schemas/` folders |
| [ErrorBoundary.tsx](../assets/frontend/src/components/feedback/ErrorBoundary.tsx), [ErrorMessage.tsx](../assets/frontend/src/components/feedback/ErrorMessage.tsx) | `frontend/src/components/feedback/` |
| [theme-provider.tsx](../assets/frontend/src/providers/theme-provider.tsx), [theme-context.ts](../assets/frontend/src/providers/theme-context.ts), [use-theme.ts](../assets/frontend/src/hooks/use-theme.ts) | `frontend/src/providers/`, `frontend/src/hooks/` |
| [language.ts](../assets/frontend/src/lib/language.ts) | `frontend/src/lib/` |

`ErrorMessage.tsx` uses `lucide-react` and the `destructive` token, so define the tokens before using it.

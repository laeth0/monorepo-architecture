---
name: monorepo-architecture
description: Plan, scaffold, and extend a full-stack monorepo built from an ASP.NET Core backend with Clean Architecture and vertical slices, a feature-based React web client, requirement specifications in docs/requirement, AGENTS.md instructions, OpenWolf, and Docker Compose. Use it whenever someone starts a new full-stack project, adds a backend or frontend feature, decides where a file belongs, sets up authentication, database, tests, localization, design system, or Docker, or writes requirements in a repository of this shape, even if they never say "monorepo". The backend architecture applies only to ASP.NET Core and the frontend architecture only to React web; for other stacks, such as NestJS or mobile, only the repository-level practices apply.
---

# Start a monorepo project

When presenting a plan or explaining the setup, pair each step with a short reason tied to the project. Explain which problem the step solves, especially when proposing a folder, dependency, or shared implementation. For an ASP.NET Core backend, use the bundled source files for the prescribed implementations. Use the requested project's name in its solution and settings, and adapt example features and business rules to the target project.

Read the [complete ASP.NET Core backend reference](references/backend.md) before planning or implementing any ASP.NET Core backend work. It contains the backend architecture, coding conventions, setup notes, examples, and links to the bundled implementations.

## Check the stack first

The architecture in this skill belongs to ASP.NET Core backends and React web clients. Before you open a reference or copy an asset, identify each component's framework from the brief and the project files. Decide for each component on its own.

| Component | Built with | What to apply |
| --- | --- | --- |
| Backend | ASP.NET Core | The backend architecture: the backend references and the backend assets |
| Backend | Any other framework, such as NestJS | That framework's conventions and the project's own patterns. Leave the ASP.NET Core architecture, references, and assets unused |
| Web client | React | The frontend architecture: the frontend reference and the frontend assets |
| Client | A mobile app (including React Native), or another web framework such as Angular or Vue | That platform's conventions and the project's own patterns. Leave the React architecture, reference, and assets unused |

Every stack still gets the repository-level practices: one directory per component, the root `AGENTS.md` and `CLAUDE.md`, the requirements workflow in `docs/requirement/`, OpenWolf, and Docker Compose for the services. For another stack, write its Dockerfile, Compose entries, and environment files to suit that stack. In the [engineering workflow](references/engineering-workflow.md), the sections on API, time, and persistence conventions are for ASP.NET Core only.

## Where to read

| You are about to | Read |
| --- | --- |
| Do any ASP.NET Core backend work | [Backend reference](references/backend.md), the primary guide |
| Write a use case, controller, query, or background worker | [Application patterns](references/application-patterns.md), then [vertical slices](references/vertical-slices.md) for a worked layout |
| Add or change backend behavior that needs tests | [Integration testing](references/integration-testing.md) |
| Work on sign-in, sessions, or tokens | [Login security](references/login-security.md) |
| Run migrations, seed data, build containers, or prepare deployment | [Production operations](references/production-operations.md) |
| Do any React web client work | [Frontend architecture](references/frontend.md), the frontend counterpart of the backend reference |
| Sign in a mobile or other non-browser client against an ASP.NET Core backend | [Non-browser sign-in](references/login-security.md#confirm-the-flow-for-non-browser-clients) |
| Clarify, plan, or review a feature, or write requirements | [Engineering workflow](references/engineering-workflow.md), including the role of `docs/requirement/` |

## How to treat the guidance

- **Required conventions** are the rules in the `AGENTS.md` templates and the obligations in the references. Follow them unless the project owner changes them.
- **Reference implementation patterns** and the bundled source files show how the conventions were built. Start from them and adapt them to the target project.
- **Examples** include domain names such as units and customers, PostgreSQL and EF Core, the React libraries, colors, fonts, and numeric limits. Choose the target project's own and confirm business values with the owner.

When a documented rule and the code of a project disagree, record both and ask before choosing.

## Clarify the project before scaffolding

Read the project brief, repository instructions, and any existing requirements. Confirm the first workflows, actors and permissions, API behavior, data and persistence needs, and deployment constraints. Confirm whether the client is a web frontend, a mobile app, or both, and which client technology the project uses. Confirm tenancy, retention, supported languages, and the identity model before applying the backend examples. Ask only about unresolved decisions that affect the design or expected behavior. Record the agreed scope and acceptance criteria in `docs/requirement/` before implementation.

**Why.** A shared brief gives the API and client the same expected behavior and lets the team choose the right development setup for each platform.

## Scaffold the repository root

The tree shows an ASP.NET Core backend with a React web client.

```text
repository/
├── .wolf/                  OpenWolf context files
├── .local/                  Ignored local files, such as the HTTPS certificate
├── backend/
│   ├── .dockerignore
│   ├── AGENTS.md
│   ├── CLAUDE.md
│   ├── Dockerfile
│   ├── global.json
│   └── README.md
├── docs/
│   └── requirement/
│       ├── open-questions.md
│       └── README.md        Feature specification index
├── frontend/
│   ├── .dockerignore
│   ├── .gitignore
│   ├── AGENTS.md
│   ├── CLAUDE.md
│   ├── Dockerfile
│   └── README.md
├── .env.example
├── .gitignore
├── AGENTS.md
├── CLAUDE.md
├── compose.yaml
└── README.md
```

Use `frontend/` for the web client. For a mobile project, use the agreed client directory, such as `mobile/`, and give it the same component README. If the project includes both, keep each client in its own directory. Keep their build and runtime choices in their respective directories and document the API contract they share with the backend.

- For every new project, copy the bundled [AGENTS.md](assets/repository-root/AGENTS.md) and [CLAUDE.md](assets/repository-root/CLAUDE.md) directly to the repository root. Apply this step for any chosen database, including MongoDB. Keep the `@AGENTS.md` import in `CLAUDE.md`. If the repository already has either file, merge the applicable guidance and preserve its existing rules.
- For a React web client, copy the bundled [frontend AGENTS.md](assets/frontend/AGENTS.md) and [frontend CLAUDE.md](assets/frontend/CLAUDE.md) directly to `frontend/`. For an ASP.NET Core API, copy the bundled [backend AGENTS.md](assets/backend/AGENTS.md) and [backend CLAUDE.md](assets/backend/CLAUDE.md) directly to `backend/`. Track these files and keep the `@AGENTS.md` imports. Adapt client and database details to the selected stack. Merge applicable guidance if either destination file already has project rules.
- Start a React web client from the [templates in the frontend reference](references/frontend.md#templates), an ASP.NET Core API from the [templates in the backend reference](references/backend.md#scaffold-the-backend-directory), and the specifications from the [requirement templates](references/engineering-workflow.md#the-role-of-docsrequirement). Each table names the destination of every file.
- Create `frontend/.gitignore` for frontend dependencies, build and coverage output, logs, and local environment files. Keep a safe frontend `.env.example` tracked when the client uses environment files. Apply the equivalent conventions in the mobile client directory when applicable.
- Use root `README.md` for the project overview, prerequisites, environment setup, full-stack commands, and links to component guides. Put backend configuration, migrations, seeding, and tests in `backend/README.md`. Put client setup, platform tooling, API configuration, and client checks in its own `README.md`.
- Maintain approved business rules in `docs/requirement/`, with an index and living specifications shared by the backend and clients. Follow the [engineering workflow](references/engineering-workflow.md) for requirements, API contracts, and implementation review.

**Why.** The root explains how the repository works as a whole. Component guides keep local commands discoverable, and shared instructions and requirements give each agent and component the same starting point.

## Use OpenWolf at the repository root

Use OpenWolf for every new monorepo. If the `openwolf` command is missing, install it with `npm install -g openwolf`, which needs Node.js 20 or later (see the [OpenWolf repository](https://github.com/cytostack/openwolf)). During repository setup, run the following exact command from the root to initialize `.wolf/` and configure Claude Code and Codex hooks before starting component work.

```powershell
openwolf init --agent claude codex
```

Record the project's OpenWolf workflow in root `AGENTS.md` and reference it from `CLAUDE.md`.

At session start, read `.wolf/OPENWOLF.md` and use `.wolf/STATUS.md` when resuming. Search `.wolf/anatomy.md` for the relevant path before opening unfamiliar files, and check `.wolf/cerebrum.md` before generating code. Let the installed hooks maintain the records they own and keep the handoff current according to the repository protocol. Start with the new repository's own OpenWolf context.

**Why.** A single OpenWolf context covers changes that span the backend, client, and shared documentation.

## Run the stack with Docker Compose

- Keep `compose.yaml` and `.env.example` at the repository root. The example lists the variables Compose needs, such as service ports, database settings, and the client's API target. Use safe sample values or placeholders, then copy it to a local `.env` and fill in the required values. Track `.env.example` and ignore `.env` in root `.gitignore`.
- Create `backend/Dockerfile` and, for a web client, `frontend/Dockerfile`. Give each component its own `.dockerignore`. Define both services and their supporting services, such as PostgreSQL, in root `compose.yaml`. Point each service's build context to its component directory and run `docker compose up --build` from the root. Set a reachable API URL or configure the web frontend's proxy, and pass only public configuration to the frontend.
- For ASP.NET Core with PostgreSQL and a Vite web client, start from these templates, replace `projectname` and `ProjectName`, and remove services or volumes the project does not use. See [containers and the local stack](references/production-operations.md#containers-and-the-local-stack) for the certificate and the reasons behind the settings.

  | Template | Destination |
  | --- | --- |
  | [compose.yaml](assets/repository-root/compose.yaml) | `compose.yaml` |
  | [env.example.template](assets/repository-root/env.example.template) | `.env.example` |
  | [gitignore.template](assets/repository-root/gitignore.template) | `.gitignore` |

- For a mobile project, use Compose to run the backend and its dependencies. Run the app through its platform tooling and configure an API URL reachable from the emulator or device.
- Document which variables Compose passes into each container, any required local setup, how to verify the services are healthy, and the URLs or commands developers use to reach them.

For example, these build entries make Compose use `backend/Dockerfile` and `frontend/Dockerfile` respectively. Add the ports, environment settings, and supporting services required by the project.

```yaml
services:
  backend:
    build: ./backend
  frontend:
    build: ./frontend
```

**Why.** Each Dockerfile defines the build and runtime for its own component. The root Compose file builds and starts them together, while mobile development can share the backend services through its device or emulator workflow.

## Build and verify the components

- For an ASP.NET Core API, follow the backend reference and complete its build and integration checks before reporting the backend ready.
- When changing ASP.NET Core backend behavior, test against the selected database. Follow the [PostgreSQL integration testing guide](references/integration-testing.md) for PostgreSQL projects. Use the applicable parts of the [production operations guide](references/production-operations.md) for deployment, migrations, and production quality checks.
- For the client, follow its agreed technology and component instructions. Verify each affected component and the API contract between them. Run the Compose stack for web integration checks and use the mobile tooling for device or emulator checks when relevant. Report verification gaps.

**Why.** A component can build successfully and still disagree with another component on routes, configuration, or behavior. Repository-level checks catch those integration gaps.

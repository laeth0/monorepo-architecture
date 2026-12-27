# monorepo-architecture

An agent skill for planning, scaffolding, and extending a full-stack monorepo:

- ASP.NET Core backend with Clean Architecture and vertical slices
- Feature-based React web client
- Requirement specifications in `docs/requirement/`
- `AGENTS.md` instructions, OpenWolf, and Docker Compose

The backend architecture applies only to ASP.NET Core, and the frontend architecture only to React web. With another stack, such as NestJS or a mobile app, only the repository-level practices apply.

## Install

```bash
npx skills add https://github.com/laeth0/monorepo-architecture --skill monorepo-architecture
```

This installs the skill into the current project. Add `--global` to make it available in all your projects. Your agent loads it when a request matches it.

## Requirements for scaffolded projects

- [OpenWolf](https://github.com/cytostack/openwolf), which needs Node.js 20 or later. It is a separate project under its own license (AGPL-3.0).
- The .NET SDK, Node.js, and Docker, depending on the parts of the stack you build.

## Contents

| Path | What it holds |
| --- | --- |
| `SKILL.md` | The entry point and scaffolding steps |
| `references/` | Backend, frontend, testing, security, and operations guides |
| `assets/` | Source files and templates copied into new projects |

## License

[MIT](LICENSE)

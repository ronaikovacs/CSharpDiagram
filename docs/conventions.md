# Conventions

## Code

**C#**
- .NET 10 (`global.json` pins SDK 10.0.400 for CI; `latestMajor` lets newer SDKs build locally; CI is the reference), `net10.0`, nullable enabled, warnings as errors, latest analyzers, code style enforced in build (`Directory.Build.props`, `.editorconfig`).
- File-scoped namespaces; namespaces follow folders (`src/Csd.Core/Model/…` → `Csd.Core.Model`).
- Module rules in [architecture.md](architecture.md#dependency-rules): public contract in the module's root namespace, implementation in `<Module>.Internal` with `internal` types.
- Immutable records for data; no static mutable state; `async` methods end with `Async` and use `ConfigureAwait(false)` outside tests.
- Private fields `_camelCase`; constants and static readonly fields `PascalCase`.
- NuGet versions only in `Directory.Packages.props`.

**TypeScript**
- `strict`, `noUncheckedIndexedAccess`, `exactOptionalPropertyTypes` (`tsconfig.base.json`).
- ES modules; one concept per file; named exports.
- `packages/canvas` must not import `vscode`; contract types only from `@csd/contract` (generated, never edited by hand).

**Naming**
- Product: CSD (C# Diagram). .NET namespaces start with `Csd.`; the diagram attributes are in namespace `Csd` (csd-syntax 4.1).
- VS Code: extension `csd-vscode`, ids and settings prefixed `csd.` (`csd.diagram`, `csd.createCsd`, `csd.grid`).
- Domain words as in the glossary of [vision.md](vision.md#glossary).

## Testing

| Level | Tool | Where | What |
|---|---|---|---|
| Unit | xUnit | `tests/Csd.Core.Tests` | Per module and rule; one test per spec rule where practical |
| Golden | xUnit | `tests/Csd.Core.Tests` + `tests/fixtures` | `.csd` → `.model.json`; `.csd` + edit → text (diagram-contract 10) |
| Architecture | NetArchTest | `tests/Csd.ArchitectureTests` | Module dependency rules |
| Integration | xUnit | `tests/Csd.Core.Tests` (engine process tests) | JSON-RPC round trips with `Csd.Engine` |
| Unit (TS) | Vitest | `packages/*/test` | Canvas rendering helpers, gesture → edit mapping, host message handling |
| Extension | `@vscode/test-electron` | `packages/vscode/test` | A few end-to-end flows (open, edit, undo) |

- New behaviour comes with tests; a bug fix starts with a failing test.
- No coverage percentage target; every spec rule that the code implements should have a test.

## Git

- Trunk-based: `main` is always green; short-lived branches `<type>/<task-id>-<slug>`, where `<type>` is a Conventional Commit type or `spike`, e.g. `feat/T-0012-parse-attributes`, `spike/T-0002-roslyn-minimal-edits`. Merged by pull request (squash). Spike branches are never merged.
- [Conventional Commits](https://www.conventionalcommits.org/): `feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`, `build:`, `ci:`; optional scope = module (`feat(editing): …`); reference the task id in the body.
- Pull requests use the template in `.github/pull_request_template.md`; CI (build + test for .NET and TypeScript) must pass.

## Definition of Done

A task is done when:

1. Its acceptance criteria are met.
2. `dotnet build` and `dotnet test` pass with no warnings; TypeScript: `npm run typecheck`, `npm run build`, `npm test` pass (when TypeScript changed).
3. Architecture tests pass; any new module dependency has an ADR.
4. Specs ([csd-syntax.md](csd-syntax.md), [diagram-contract.md](diagram-contract.md)) and docs are updated if behaviour or messages changed.
5. The change is reviewed (reviewer agent or the user) and merged to `main`.
6. The task file's status is `done` and the task index is updated.

## Documentation

- Specs are the source of truth for behaviour; code follows them. If code needs a different behaviour, change the spec first.
- Decisions go into an ADR ([adr/](adr/README.md)); app-level product decisions into [app-decisions.md](app-decisions.md).

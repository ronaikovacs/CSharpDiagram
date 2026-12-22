# CLAUDE.md

CSD: UML class diagrams written as C# (`.csd`), edited as diagrams in extensions for VS Code and Visual Studio 2026. A .NET 10 engine (`src/Csd.Core`, `src/Csd.Engine`) parses and rewrites `.csd` text; a TypeScript + SVG canvas (`packages/canvas`) draws it; the VS Code extension (`packages/vscode`) and the Visual Studio extension (`src/Csd.VisualStudio`) host both. They share one version, `packages/vscode/package.json` (ADR 0013).

## Read first

- `docs/README.md` — index of all docs.
- `docs/csd-syntax.md` (file format) and `docs/diagram-contract.md` (engine ↔ host ↔ canvas messages) are the specs. Behaviour follows them; change the spec first if behaviour must change.
- `docs/architecture.md` — modules and dependency rules. `docs/adr/` — decisions.
- `docs/plan/00-overview.md` — phases; `docs/tasks/README.md` — tasks.

## Key rules

- `Csd.Core` modules are namespaces: Contracts, Model, Diagram, Editing, Conversion, Export, Service. Only the dependencies in `docs/architecture.md` are allowed (checked by `tests/Csd.ArchitectureTests`). Implementation details go in `<Module>.Internal` as `internal` types. A new module dependency needs an ADR.
- `Csd.Engine` uses only `Csd.Core.Service` and `Csd.Core.Contracts`. The engine is stateless.
- The text is the only source of truth: the canvas never changes the diagram itself; it sends canvas edits, the engine returns text edits.
- `packages/canvas` must not import `vscode`. Contract types come from `@csd/contract`, generated from the C# records; never edit generated files.
- Warnings are errors; NuGet versions only in `Directory.Packages.props`.
- Conventional Commits; branches `<type>/<task-id>-<slug>`; Definition of Done in `docs/conventions.md`.

## Picking up work

1. Open `docs/tasks/README.md`, find the current phase, take the first `todo` task whose dependencies are `done`.
2. Read its phase doc in `docs/plan/` (goal, outline, agents and handoffs).
3. Set the task to `doing`, work on a branch, meet the acceptance criteria, set it to `review`.
4. Module phases start by detailing the module contract and creating tasks (module-phase skill); planning uses the planning-phase skill.

## Commands

- `dotnet build Csd.slnx` / `dotnet test Csd.slnx`
- Visual Studio extension (Windows): `npm run build`, then `dotnet build Csd.VisualStudio.slnx` / `dotnet test Csd.VisualStudio.slnx`
- `npm install`, `npm run typecheck`, `npm run build`, `npm test` (root; Node.js ≥ 22)
- Canvas dev harness: `npm run dev -w @csd/canvas`

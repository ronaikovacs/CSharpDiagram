# Phase 09 — Module: Conversion

> Code: `Csd.Core.Conversion` + commands in `packages/vscode` · Status: **outline** (detailed at the start of the phase with the module-phase skill).

## Goal

Create and update `.csd` files from C# code: *Create .csd*, *Add to Diagram* (command; drop postponed, spike T-0005) and *Update from Code*.

## Entry criteria

- Phase 01 signed off; dependencies done: Contracts, Model; the engine host (06) and the VS Code extension (08) for wiring.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** reading `.cs` files and folders (no project loading); csd-syntax 6.1 conversion (strip bodies, initializers and real attributes, expand records and primary constructors, merge partials, keep doc comments); adding `using Csd;`, `Version` and `Include`; *Add to Diagram* inserting types without `Position` (placed by auto-layout); 6.2 update (match by qualified name and member signature, keep attributes); the Service methods, JSON-RPC requests and contract additions for these (decided at phase start); VS Code commands, Explorer menus (multi-select), save dialog. No drop handling in v1 (spike T-0005). Decided at phase start: where *Update from Code* finds the `.cs` sources (the `.csd` has only `Include` patterns and the engine is stateless: workspace scan, a stored folder, or a prompt), and whether *Add to Diagram* without an active diagram asks with a quick pick of open `.csd` files (the current `package.json` `when` clause hides it instead).
- **Out:** skeleton generation (6.3, later); project loading (later).

**Depends on:** Conversion module: Contracts, Model. Wiring: Service (phase 06) and `packages/vscode` (phase 08).

**Owned data:** None (stateless).

**Key interfaces (names, detailed at phase start):** `CsdGenerator` (create), `CsdUpdater` (update / add types), engine requests `csd/create`, `csd/addTypes`, `csd/update` (names final at phase start).

**Rough scope:** Medium.

**Acceptance criteria (high level)**

- *Create .csd* on `examples/AbstractFactory/AbstractFactory.cs` produces a `.csd` equivalent to the example (modulo diagram attributes).
- *Add to Diagram* on a `.cs` file or folder adds its types to the active diagram; types already present are unchanged.
- *Update from Code* keeps all diagram attributes of matched types and members (csd-syntax 6.2 rules tested).

## Contract

*To be written at the start of the phase: public types, their responsibilities, and examples.*

## Tasks

*Created at the start of the phase in [../tasks/](../tasks/README.md) and listed here.*

## Agents and handoffs

| Step | Role | Input | Output (handoff artifact) |
|---|---|---|---|
| 1 | Architect / designer | This outline, specs, ADRs | *Contract* section added to this doc: public types and their responsibilities; tasks `T-NNNN` created in `docs/tasks/` |
| 2 | Implementer | One task file | Code + unit tests on a short-lived branch; task status `review` |
| 3 | Tester | Task acceptance criteria | Additional tests (golden tests on fixtures where relevant); test notes in the task file |
| 4 | Reviewer | Diff, task, architecture rules | Review notes; task `done` or back to step 2 |

Parallelism only for tasks that touch separate files. **Final say:** the user. Stop and ask when the spec is ambiguous, when a change needs a new module dependency (ADR), or when the contract (diagram-contract.md) has to change.

## Exit criteria

- All tasks of this phase `done`; acceptance criteria above met.
- `dotnet build`, `dotnet test`, `npm run typecheck`, `npm run build`, `npm test` pass; architecture tests pass.
- Specs updated where the implementation clarified them.
- User sign-off.

# Phase 08 — Module: VS Code extension

> Code: `packages/vscode` · Status: **outline** (detailed at the start of the phase with the module-phase skill).

## Goal

Host the diagram editor in VS Code: own the document, run the engine, bridge canvas and engine, provide the code view and commands.

## Entry criteria

- Phase 01 signed off; dependencies done: `@csd/contract`, the canvas bundle, the engine process.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** custom text editor `csd.diagram` (default for `*.csd`) with the canvas webview (CSP, resource URIs); runtime acquisition via the .NET Install Tool and engine process lifecycle (start, restart on crash, stop); flows 2.1–2.3 of diagram-contract (debounced render, version check, one undo step per edit); *Open as Code* / *Reveal*; `csd` language and grammar (ADR 0008) with diagnostics in Problems; settings `csd.*` (mapped to the `diagram/edit` settings: `csd.routes.jogThreshold` → `jogThreshold`, defaulting to the grid size when a grid is set and the setting is not changed; `csd.routes.minStub` → `minStub`); output channel for engine logs; diagnostics for `.csd` text documents also when no diagram is open (the host calls `diagram/render` for open `csd` documents and publishes only the diagnostics, ADR 0008).
- **Out:** the conversion commands (phase 09) and the *Export as SVG* command (phase 10), engine and VS Code side; the placeholders in `package.json` stay until then.

**Depends on:** `@csd/contract`, the canvas bundle, the engine process.

**Owned data:** Per open diagram: the webview, the last model's document version.

**Key interfaces (names, detailed at phase start):** `activate`, `DiagramEditorProvider`, `EngineClient`, `RuntimeLocator`, `DiagnosticsPublisher`.

**Rough scope:** Medium. Includes a follow-up spike: find a way to make drops from the VS Code Explorer reach the diagram webview (T-0005 found none on 1.149/Windows; try other versions/platforms, proposed APIs, OS Shift-drop with file contents). Engine start per spike T-0006: `RuntimeLocator` = `dotnet.findPath`, then `dotnet.acquire` with progress (first download about 9 s; `undefined` = failure, Install Tool shows its own error, we add one *Retry* message); dispose the connection on process exit; engine publish output (13 MB, no `.pdb`) in `packages/vscode/engine/`. Also fix: a `.csd` opened from the command line opens as text, not in the default custom editor (seen in T-0005/T-0007).

**Acceptance criteria (high level)**

- Opening `AbstractFactory.csd` shows the diagram; dragging a box changes `Position` in the text; undo restores it.
- Reopening as text shows C# colouring and engine diagnostics, no C# extension errors.
- Killing the engine process recovers on the next request.
- A few `@vscode/test-electron` integration tests cover open, edit, undo.
- Before the release candidate, open, edit and engine start are checked by hand on at least one platform other than Windows (macOS or Linux).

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

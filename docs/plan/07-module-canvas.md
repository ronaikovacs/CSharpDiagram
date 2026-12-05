# Phase 07 — Module: Canvas

> Code: `packages/canvas` · Status: **outline** (detailed at the start of the phase with the module-phase skill).

## Goal

Draw a `DiagramModel` as SVG and turn the user's gestures into canvas edits, as specified in diagram-contract 4, 5 and 7.

## Entry criteria

- Phase 01 signed off; dependencies done: `@csd/contract`.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** SVG rendering of boxes, compartments, edges with markers and labels, qualifiers, notes; selection, zoom and pan; gestures from app-decisions *Route editing* (move/resize boxes, drag segments and corners, insert steps, straighten corners, drag anchors and labels), notes, context menus (collapse, colour, edge kind, hide/show, open as code, export — the canvas draws the entry and sends the `export` message, phase 10 handles it in the host); provisional feedback while dragging (5.3); `ready` with measured `TextMetrics`; message handling (7); theme; dev harness loading fixture JSON.
- **Out:** layout, routing, text editing — all from the engine.

**Depends on:** `@csd/contract`.

**Owned data:** View state only: selection, viewport, in-progress gesture.

**Key interfaces (names, detailed at phase start):** `createCanvas(element, postMessage)` entry point, `Renderer`, `GestureController`, `MessageBridge`.

**Rough scope:** Large; runs in parallel with phases 03–06 against fixtures.

**Acceptance criteria (high level)**

- The dev harness renders the AbstractFactory fixture to match `examples/AbstractFactory/AbstractFactory.svg`.
- Every gesture produces the `CanvasEdit` listed in diagram-contract 5 (Vitest tests on the gesture controller).
- No import from `vscode`; the canvas works in a plain browser page.
- Selection and viewport survive a model update when ids are unchanged.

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

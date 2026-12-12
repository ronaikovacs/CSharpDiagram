# Phase 15 — Polish and speed

> Code: `Csd.Core.Editing`, `Csd.Core.Diagram`, `Csd.Core.Export`, `packages/canvas` · Status: **signed off** 2026-12-13 (released in v0.4.0)

## Goal

Make everyday editing fast and smooth before more features and before a public release. Everything here is in the engine and the canvas, so the Visual Studio extension gets it too (app-decisions *Hosts*).

## Entry criteria

- v0.3.0 released (phases 13 and 14 signed off).
- The user has approved phases 15–18.

## Scope

| # | Item | Source |
|---|---|---|
| 1 | Edits stay fast in big files: under 1 s for one edit at 200 types | T-0104 (bug from the T-0099 review) |
| 2 | Lines that share a path draw the shared part once, so dashed overlaps stay dashed | the user, 2026-12-12 |
| 3 | Hovering a box shows its + icons, without selecting it first | the user, 2026-12-12 |
| 4 | Drag on the background draws a selection rectangle; dragging a selected box moves the whole selection in one undo step | app-decisions *Later* (the canvas comment "a selection rectangle comes later") |

### Later (not in this phase)

- Copy and paste of types; alignment tools.

## Tasks

| Id | Title | Depends on |
|---|---|---|
| [T-0104](../tasks/T-0104-edit-pipeline-performance.md) | Edits are quadratic in the file size | — |
| [T-0105](../tasks/T-0105-shared-line-parts.md) | Draw the shared part of joined lines only once | — |
| [T-0106](../tasks/T-0106-hover-shows-plus.md) | Hovering a box shows its + icons | — |
| [T-0107](../tasks/T-0107-selection-rectangle.md) | Selection rectangle; move several boxes at once | T-0106 |
| [T-0108](../tasks/T-0108-phase-15-end-to-end.md) | End-to-end check of phase 15 in VS Code, and release 0.4.0 | T-0104–T-0107 |

T-0104 is engine-only and runs in parallel with the canvas tasks. T-0105, T-0106 and T-0107 touch `packages/canvas` and run one after the other.

## Decisions

| # | Decision | Module |
|---|---|---|
| D-190 | The engine caches the models of the last 8 texts and the diagram per model and metrics; results are immutable and deterministic, so the engine stays stateless from the host's view (ADR 0004 allows it). Night decision, T-0104. | Model, Diagram |
| D-191 | Lines on the same path draw the shared part once, only when they look the same (solid with solid, dashed with dashed); a selected line is drawn whole on top; end markers stay on their own end segment. Canvas and SVG export do the same. Night decision, T-0105. | Canvas, Export |
| D-192 | The selection rectangle selects boxes and notes wholly inside. Dragging a selected box or note moves every selected box and note in one batch; selected lines and members don't move on their own. Night decision, T-0107. | Canvas |

## Agents and handoffs

As phase 14: implementers on `feat/T-NNNN-…` / `fix/T-NNNN-…` branches, a separate reviewer agent per task, the user for the check in VS Code.

**Final say:** the user. Stop and ask before format or contract changes and releases.

## Exit criteria

- All tasks done; `dotnet test`, `npm test`, typecheck and CI green.
- The user checks every *Scope* row in VS Code and signs off; release 0.4.0 with their go-ahead.

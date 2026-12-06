# Phase 07 — Module: Canvas

> Code: `packages/canvas` · Status: **done** · Signed off by the user on 2026-12-07. (all tasks done 2026-12-07, PR #20.)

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

Written 2026-12-07 at the start of the phase (overnight run; decisions D-46..D-52 below and in the night report). Package `@csd/canvas`, no import from `vscode`; contract types only from `@csd/contract`.

### Entry point

```ts
export interface Canvas {
  receive(message: HostMessage): void;   // model, editRejected, select, theme (diagram-contract 7.1)
  dispose(): void;
}
// Measures TextMetrics, sends `ready`, then draws every `model` it receives.
export function createCanvas(element: HTMLElement, postMessage: (message: CanvasMessage) => void, options?: CanvasOptions): Canvas;
```

### Modules (`src/`)

| File | Responsibility | Pure? |
|---|---|---|
| `svg.ts` | `SvgNode` (tag, attributes, children, text) with `toDom` and `toMarkup` | yes |
| `render.ts` | `renderModel(model, view): SvgNode`: boxes (header, stereotype « », compartments, member lines), edges (polyline, markers, dashes), labels, qualifiers, notes and connectors; `data-id` / `data-part` on every hit target; selection classes | yes |
| `styles.ts` | CSS for the canvas, using the host's theme variables (`--vscode-*`) with fallbacks; theme kind as a class | yes |
| `metrics.ts` | `measureMetrics(document)`: `charWidth` of the monospace font with a 2D canvas context; defaults from diagram-contract 8 | DOM |
| `viewport.ts` | Zoom and pan state; screen ↔ diagram coordinates; zoom to fit | yes |
| `selection.ts` | Selected ids; kept across models when the ids still exist | yes |
| `routeEditing.ts` | Orthogonal polyline operations of app-decisions *Route editing*: move segment, move corner, insert step, straighten corner, make the automatic tail explicit, slide an end along a side | yes |
| `gestures.ts` | `GestureController`: pointer down / move / up in diagram coordinates on a hit target → provisional geometry while dragging (5.3) and one `CanvasEdit` at the end | yes |
| `commands.ts` | Context-menu entries per target (collapse, colour, edge kind, hide / show, reset size / route / anchor, notes, open as code, export) → `CanvasEdit` or host message | yes |
| `bridge.ts` | `MessageBridge`: current document version and model, provisional state dropped on `model` / `editRejected`, greyed-out last model when a `model` message has no model | yes |
| `canvas.ts` | `createCanvas`: DOM wiring of all of the above | DOM |

### Decisions

| Id | Decision | Area |
|---|---|---|
| D-46 | The renderer builds a small virtual SVG tree (`SvgNode`) and only `canvas.ts` touches the DOM, so rendering and gestures are tested with Vitest without a DOM library (no jsdom dependency). | Canvas |
| D-47 | Hit targets carry `data-id` (element id) and `data-part` (`box`, `header`, `member`, `resize`, `segment:<i>`, `corner:<i>`, `end:from|to`, `label`, `note`); the gesture controller works on these, not on DOM events. | Canvas |
| D-48 | Provisional feedback while dragging a box: attached edges are drawn as a simple orthogonal path (straight if aligned, else one corner) between the moved anchors; while rerouting, the edited polyline itself. Dropped on the next `model` or `editRejected`. | Canvas |
| D-49 | Context menus are drawn by the canvas (HTML overlay), so they are the same in VS Code and WebView2; colours come from a short fixed palette plus "none". | Canvas |
| D-50 | A drag shorter than 3 screen pixels is a click (selection), not an edit. | Canvas |
| D-51 | Drag edits are whole diagram units (deltas rounded); anchor positions keep 3 decimals. The values go into the `.csd` text. | Canvas |
| D-52 | User box colours are light pastels, so text in a coloured box stays dark in every theme (a dark colour written by hand gets poor contrast; acceptable for now). | Canvas |
| D-68 | Right-drag (and middle-drag) pans the view; a right-click that moves less than 3 px still opens the context menu. Left-drag on empty space no longer pans: it only clears the selection, and is kept for a selection rectangle later. Added after phase 08 hand testing. | Canvas |

## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0033](../tasks/T-0033-canvas-renderer.md) | `SvgNode`, renderer, styles | — |
| [T-0034](../tasks/T-0034-canvas-shell.md) | Viewport, selection, metrics, message bridge, `createCanvas`, dev harness | T-0033 |
| [T-0035](../tasks/T-0035-canvas-gestures.md) | Gesture controller: boxes, notes, anchors, labels; provisional feedback | T-0034 |
| [T-0036](../tasks/T-0036-canvas-route-editing.md) | Route editing gestures | T-0035 |
| [T-0037](../tasks/T-0037-canvas-commands.md) | Context menus and commands | T-0034 |

## Agents and handoffs

| Step | Role | Input | Output (handoff artifact) |
|---|---|---|---|
| 1 | Architect / designer | This outline, specs, ADRs | *Contract* section added to this doc: public types and their responsibilities; tasks `T-NNNN` created in `docs/tasks/` |
| 2 | Implementer | One task file | Code + unit tests on a short-lived branch; task status `review` |
| 3 | Tester | Task acceptance criteria | Additional tests (golden tests on fixtures where relevant); test notes in the task file |
| 4 | Reviewer | Diff, task, architecture rules | Review notes; task `done` or back to step 2 |

Parallelism only for tasks that touch separate files. **Final say:** the user. Stop and ask when the spec is ambiguous, when a change needs a new module dependency (ADR), or when the contract (diagram-contract.md) has to change.

## Follow-ups (after review)

- P-03 (decided 2026-12-07): the host re-sends the current model when an edit gives no text edits (diagram-contract 2.3 step 7); implemented by the host in phase 08.
- `metricsChanged` (7.2) is not sent yet; `select` does not scroll the element into view.
- Member edges have no "Go to Code" menu entry.

## Exit criteria

- All tasks of this phase `done`; acceptance criteria above met.
- `dotnet build`, `dotnet test`, `npm run typecheck`, `npm run build`, `npm test` pass; architecture tests pass.
- Specs updated where the implementation clarified them.
- User sign-off.

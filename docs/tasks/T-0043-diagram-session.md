---
id: T-0043
type: task
phase: 08-module-vscode
module: vscode
status: todo
priority: high
depends-on: []
---

# T-0043: `DiagramSession`, settings mapping, `elementAt`

## Description

`DiagramSession` (Mediator, no `vscode` import): flows 2.1–2.3 of diagram-contract for one document. `ready` → render with the canvas metrics → `model`; `metricsChanged` → re-render; `documentChanged` → render debounced by 150 ms (D-59), results for older versions are dropped; `edit` → version check (`stale` → `editRejected` + `model`), `diagram/edit`, engine errors → `editRejected invalid` with the message, edits applied as one change, **no edits → re-send the model at once (P-03)**. `select`, `theme`, `openAsCode`, `export` pass through. `readEditSettings` maps `csd.*` to `EditSettings` (jogThreshold defaults to the grid size when a grid is set and the setting is unchanged). `elementAt(model, position)` returns the innermost box, member line or note whose source range contains the position.

## Acceptance criteria

- [ ] Vitest with fake document, engine and post: every row of the flows above, including stale, invalid, unreadable, no-op and debounce.
- [ ] An edit followed by the document change sends exactly one new `model`.
- [ ] `readEditSettings`: defaults, grid → jogThreshold rule, explicit jogThreshold wins.
- [ ] `elementAt` on the AbstractFactory model: a member line, a box header, a note, outside → undefined.

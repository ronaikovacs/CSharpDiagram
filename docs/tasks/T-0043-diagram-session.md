---
id: T-0043
type: task
phase: 08-module-vscode
module: vscode
status: review
priority: high
depends-on: []
---

# T-0043: `DiagramSession`, settings mapping, `elementAt`

## Description

`DiagramSession` (Mediator, no `vscode` import): flows 2.1–2.3 of diagram-contract for one document. `ready` → render with the canvas metrics → `model`; `metricsChanged` → re-render; `documentChanged` → render debounced by 150 ms (D-59), results for older versions are dropped; `edit` → version check (`stale` → `editRejected` + `model`), `diagram/edit`, engine errors → `editRejected invalid` with the message, edits applied as one change, **no edits → re-send the model at once (P-03)**. `select`, `theme`, `openAsCode`, `export` pass through. `readEditSettings` maps `csd.*` to `EditSettings` (jogThreshold defaults to the grid size when a grid is set and the setting is unchanged). `elementAt(model, position)` returns the innermost box or member line whose source range contains the position.

## Acceptance criteria

- [x] Vitest with fake document, engine and post: every row of the flows above, including stale, invalid, unreadable, no-op and debounce.
- [x] An edit followed by the document change sends exactly one new `model`.
- [x] `readEditSettings`: defaults, grid → jogThreshold rule, explicit jogThreshold wins.
- [x] `elementAt` on the AbstractFactory model: a member line, a box, outside → undefined.

## Notes

- Review: obsolete renders are cancelled (diagram-contract 6.1); after a webview reload `select` waits for the new model.
- Follow-up: Reveal on a member drawn as an edge selects its box, since the model has no source range for edge members. Selecting the edge needs that range in the contract (Edge or a member table); left for a later phase.

- Deviation: notes have no source range in the model (diagram-contract 4.3), so `elementAt` finds boxes and member lines only; the contract section was changed to match.
- A host failure (no runtime, engine down) reaches the canvas as `model` without `model` and one diagnostic with code `CSD-HOST`, so the canvas shows it in its status line.
- `src/diagramSession.ts`, `src/settings.ts`, `src/reveal.ts`; tests in `test/diagramSession.test.ts` and `test/settingsReveal.test.ts`.

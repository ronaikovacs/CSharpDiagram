---
id: T-0055
type: task
phase: 10-module-export
module: export
status: review
priority: high
depends-on: [T-0054]
---

# T-0055: `CsdService.Export` and `diagram/export`

## Description

`CsdService.Export` and the engine method `diagram/export` (D-81). See the contract in [10-module-export.md](../plan/10-module-export.md).

## Acceptance criteria

- [x] An engine test calls `diagram/export` over JSON-RPC and gets the golden SVG.
- [x] A text with nothing to draw gives `UnreadableText`.

## Notes

- 2026-12-07: `CsdService.Export` renders as `Render` and passes the model to `SvgExporter`; nothing to draw → `UnreadableText` (D-81). Engine method `diagram/export`. Tests: 2 engine (golden SVG, unreadable), 1 service (a text with errors that still draws exports). diagram-contract 6.2 says what the content is.

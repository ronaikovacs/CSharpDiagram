---
id: T-0055
type: task
phase: 10-module-export
module: export
status: todo
priority: high
depends-on: [T-0054]
---

# T-0055: `CsdService.Export` and `diagram/export`

## Description

`CsdService.Export` and the engine method `diagram/export` (D-81). See the contract in [10-module-export.md](../plan/10-module-export.md).

## Acceptance criteria

- [ ] An engine test calls `diagram/export` over JSON-RPC and gets the golden SVG.
- [ ] A text with nothing to draw gives `UnreadableText`.

## Notes


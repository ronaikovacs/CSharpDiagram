---
id: T-0056
type: task
phase: 10-module-export
module: export
status: todo
priority: high
depends-on: [T-0055]
---

# T-0056: VS Code: *Export as SVG*

## Description

`EngineClient.export`; the canvas `export` message and the `csd.exportSvg` command open a save dialog and write the file (D-80, D-82). See the contract in [10-module-export.md](../plan/10-module-export.md).

## Acceptance criteria

- [ ] The canvas menu item and the command (title bar `...` menu, palette) export the active diagram.
- [ ] An integration test exports the fixture and checks the written file.

## Notes


---
id: T-0056
type: task
phase: 10-module-export
module: export
status: done
priority: high
depends-on: [T-0055]
---

# T-0056: VS Code: *Export as SVG*

## Description

`EngineClient.export`; the canvas `export` message and the `csd.exportSvg` command open a save dialog and write the file (D-80, D-82). See the contract in [10-module-export.md](../plan/10-module-export.md).

## Acceptance criteria

- [x] The canvas menu item and the command (title bar `...` menu, palette) export the active diagram.
- [x] An integration test exports the fixture and checks the written file.

## Notes

- 2026-12-07: pure `src/svgExport.ts` (suggested name, metrics choice; 2 unit tests) and adapter `src/exportCommand.ts`; `EngineClient.export`; `DiagramSession.textMetrics`; `DiagramEditorProvider.metricsOf`. The canvas `export` message runs `csd.exportSvg` with the panel's document.
- *Export as SVG* is in the diagram title bar `...` menu (after *Update from Code*), the palette and the canvas context menu. The open document's text is exported, so unsaved changes are included.
- 1 integration test (9 in all): exports the open fixture with a target file (second argument skips the save dialog), checks the XML header, a type name and the canvas's font.
- Not checked by hand: the save dialog and the canvas menu item in a real window.
- Review: the title bar passes an editor context as second argument; arguments that are not a `Uri` are now ignored (`asUri`). An untitled diagram suggests the first workspace folder. The failure handler and `activeCsdText` are shared with the conversion commands (`commandSupport.ts`).
- Known limits: no cancel or progress for a long export; the export default metrics repeat diagram-contract 8 (as the canvas and `LOOKUP_METRICS` do).

---
id: T-0115
type: task
phase: 17-export-and-skeletons
module: vscode
status: review
priority: high
depends-on: [T-0114]
---

# T-0115: Host and canvas: *Export as Mermaid*

## Description

A command *Export as Mermaid* (editor title next to *Export as SVG*, Command Palette, canvas background menu) asks *Save as .mmd file* or *Copy to clipboard* (D-198) and calls `diagram/export` with `format: "mermaid"`.

## Acceptance criteria

- [x] Command, menus and the canvas `export { format: "mermaid" }` message.
- [x] Save writes a `.mmd` next to the `.csd` by default; clipboard copies and says so.
- [x] Wiki (*Export*) and shortcuts updated; tests for the menu entry, the file name and the save path (e2e); the quick pick and the clipboard are checked by hand (T-0118).

## Notes

- `csd.exportMermaid` next to `csd.exportSvg` in `exportCommand.ts` (same arguments: the diagram, and for tests a target file that skips the choice). Editor title overflow, Command Palette, canvas background menu.
- The canvas's `export { format: "mermaid" }` goes through the session's export port to the command.
- Shortcuts: none added (no keyboard shortcut for exports).
- Review: no blockers. Fixed: own menu slot after *Export as SVG*. Left: the export runs before the choice (a failed export shows its error first); the clipboard path has no automated test.

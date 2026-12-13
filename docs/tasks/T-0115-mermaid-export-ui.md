---
id: T-0115
type: task
phase: 17-export-and-skeletons
module: vscode
status: todo
priority: high
depends-on: [T-0114]
---

# T-0115: Host and canvas: *Export as Mermaid*

## Description

A command *Export as Mermaid* (editor title next to *Export as SVG*, Command Palette, canvas background menu) asks *Save as .mmd file* or *Copy to clipboard* (D-198) and calls `diagram/export` with `format: "mermaid"`.

## Acceptance criteria

- [ ] Command, menus and the canvas `export { format: "mermaid" }` message.
- [ ] Save writes a `.mmd` next to the `.csd` by default; clipboard copies and says so.
- [ ] Wiki (*Export*) and shortcuts updated; tests for the menu entry and the session.

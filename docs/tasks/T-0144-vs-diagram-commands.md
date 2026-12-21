---
id: T-0144
type: task
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: review
priority: high
depends-on: [T-0141]
---

# T-0144: Export as SVG / Mermaid, Arrange All, Reveal in Diagram

## Description

Export as SVG and Mermaid with a save dialog (also from the canvas's own export menu), Arrange All, and Reveal in Diagram from the code view's caret.

## Acceptance criteria

- [x] Exported SVG and Mermaid equal VS Code's for the example.
- [x] Reveal in Diagram selects the type under the caret in the open diagram (opening it if needed).
- [x] Arrange All is one undo step.

## Notes (2026-12-21)

- `Commands/DiagramCommands.cs`: port of `exportCommand.ts`, `svgExport.ts` and `reveal.ts`, behind ports, tested with fakes. The `elementAt` cases come from VS Code's tests.
- Export: same request as VS Code: the open text, the canvas's metrics or VS Code's defaults (a test reads `svgExport.ts`), the same engine. So the files are VS Code's. Mermaid offers *Save as .mmd file…* or *Copy to clipboard* in the pick dialog. The canvas's own export menu uses the same path.
- Reveal in Diagram: the caret of the active code view. It opens the diagram view (Designer) and selects the element once the view has started.
- Arrange All was done in T-0141 (one edit, so one undo step).
- Night mode, decided without the user (D-215): the Mermaid choice is the pick dialog, as VS Code's quick pick.
- After review:
  - The caret comes from the active document's code view, so split views count, and it is clamped to the line (virtual space).
  - A busy clipboard is tried again.
  - The export message shows the full path.
- The ticked criteria rest on the tests and the shared engine. Not checked in Visual Studio yet (T-0148):
  - reveal with the .csd open only as code;
  - reveal from the context menu;
  - export from the canvas menu.

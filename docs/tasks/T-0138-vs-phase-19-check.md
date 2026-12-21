---
id: T-0138
type: review
phase: 19-visual-studio-editor
module: visualstudio
status: doing
priority: high
depends-on: [T-0135, T-0136, T-0137]
---

# T-0138: Check the local VSIX (user)

## Description

The user installs the VSIX in Visual Studio 2026 and works through a short checklist with both examples: open (Open File and Solution Explorer), edit, undo, save, reopen, keys in the diagram (Delete, Escape, Ctrl+A, Ctrl+Z / Ctrl+Y in the diagram and in a text field, Ctrl+S, other Visual Studio shortcuts), light / dark / high contrast (switch the theme with a diagram open; it should follow at once), Ctrl+Z inside a canvas text field undoes only the field, code view colours, a deliberate error in the text shows in the Error List and a double-click goes to its line.

## Acceptance criteria

- [ ] Checked by the user; findings fixed or filed.

## Findings (2026-12-21, user, CI VSIX of 52a39cb in the experimental instance)

- Works: Delete, Ctrl+Z / Ctrl+Y, Ctrl+S, typing in text fields, View Code side by side, light / dark theme switch, Tools → Options (grid 20 is noticeable).
- Escape and Ctrl+A do nothing. The canvas has no select-all, and Escape only cancels a drag or placing mode, in VS Code too: not a Visual Studio issue. Open question to the user.
- Type names in the code view stay uncoloured → fixed: the lexer marks type names (declarations, base lists, generics, `new`, `typeof`, `nameof`).
- Errors are not underlined in the code view → fixed: an error tagger shows the engine's diagnostics as squiggles.
- High contrast changes nothing → Windows high contrast now also triggers the theme update (Visual Studio does not raise its theme event for it).
- Overlapping edge segments sometimes split about a pixel apart after snapping: canvas / engine, not Visual Studio; investigated separately.

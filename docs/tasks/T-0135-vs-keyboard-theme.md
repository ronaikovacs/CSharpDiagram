---
id: T-0135
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: review
priority: high
depends-on: [T-0134]
---

# T-0135: Keyboard and theme in the diagram

## Description

Keys reach the canvas or Visual Studio as in VS Code: Delete, Escape, Ctrl+A, Ctrl+Z / Ctrl+Y, Ctrl+S, and typing in canvas text fields. Visual Studio colours map to the canvas variables for light, dark and high contrast, and follow a theme change at once.

## Acceptance criteria

- [x] Undo, redo and save key presses reach the host (unit-tested message path); the real keys are checked by the user in T-0138.
- [x] A theme change in Visual Studio reaches an open diagram without reopening it (`ThemeChanged` resends the theme kind and all colours; seen by the user in T-0138).
- [ ] Light, dark and high contrast checked with screenshots. **Moved to T-0138:** the screen was locked during the night run, so screenshots show the lock screen.

## Notes

Real key presses need the user's hands-on check (T-0138).

## Result

- `Session/UndoCommands` + an `OleMenuCommand` pair on the diagram pane: Edit.Undo / Edit.Redo (Ctrl+Z / Ctrl+Y) go to the text buffer's undo history. Save needs nothing: the document is the text buffer. Unit-tested with a fake history.
- `Theme/ThemeCss`: all 29 `--vscode-*` variables the canvas and webview use, from Visual Studio's environment and common-control colours, set by one script at load and on every theme change. A test fails when the canvas starts using a variable that is not mapped. Only known names and numbers go into the script.
- High contrast: `SystemParameters.HighContrast` → `highContrast` theme kind and the contrast borders.
- With the focus inside WebView2, Visual Studio may not see the keys. So the host page (`Canvas/index.html`, Visual Studio only, not the canvas contract) forwards Ctrl+Z / Ctrl+Y / Ctrl+Shift+Z / Ctrl+S as `csd.vs.key` to the pane, except in text fields, which keep their own undo. Save runs File.Save.
- **D-212:** whether Visual Studio *also* routes the same keys (a double undo) is part of T-0138; if so, drop either path.
- **D-213:** Visual Studio has no error or warning colours for tool windows; those use VS Code's default values per theme kind.
- `check-in-vs.ps1`: diagram still opens (first model in 4 s). 82 tests pass.

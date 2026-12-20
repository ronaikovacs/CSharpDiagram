---
id: T-0135
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: todo
priority: high
depends-on: [T-0134]
---

# T-0135: Keyboard and theme in the diagram

## Description

Keys reach the canvas or Visual Studio as in VS Code: Delete, Escape, Ctrl+A, Ctrl+Z / Ctrl+Y, Ctrl+S, and typing in canvas text fields. Visual Studio colours map to the canvas variables for light, dark and high contrast, and follow a theme change at once.

## Acceptance criteria

- [ ] Undo, redo and save key presses reach the host (unit-tested message path); the real keys are checked by the user in T-0138.
- [ ] A theme change in Visual Studio reaches an open diagram without reopening it.
- [ ] Light, dark and high contrast checked with screenshots.

## Notes

Real key presses need the user's hands-on check (T-0138).

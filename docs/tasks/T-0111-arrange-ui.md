---
id: T-0111
type: task
phase: 16-layout-and-growing
module: canvas
status: todo
priority: high
depends-on: [T-0110]
---

# T-0111: Canvas and host: *Arrange All* and *Arrange Selection*

## Description

The background menu gets *Arrange All*; with two or more boxes selected, the box menu gets *Arrange Selection*. The Command Palette gets *CSD: Arrange All*. Each sends one `arrange` edit.

## Acceptance criteria

- [ ] Menus and command send `arrange` (all, or the selected boxes).
- [ ] Undo restores the old layout in one step.
- [ ] Wiki (editor, shortcuts) updated; canvas tests cover the menu entries.

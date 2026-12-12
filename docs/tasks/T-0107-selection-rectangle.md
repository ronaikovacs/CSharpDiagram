---
id: T-0107
type: task
phase: 15-polish-and-speed
module: canvas
status: todo
priority: medium
depends-on: [T-0106]
---

# T-0107: Selection rectangle; move several boxes at once

## Description

Today a left drag on the background does nothing, and several items can only be selected with Ctrl/Shift-click. A drag on the background draws a selection rectangle; dragging any selected box moves every selected box (and their notes) together.

## Acceptance criteria

- [ ] A background drag selects every box and note inside the rectangle (Ctrl/Shift adds to the selection); `Esc` cancels.
- [ ] Dragging a selected box moves the whole selection; the move is one edit and one undo step (one batch of `Position` changes), and drawn routes between moved boxes move with them.
- [ ] Delete still removes the whole selection; canvas tests cover selecting, adding and moving.

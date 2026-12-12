---
id: T-0107
type: task
phase: 15-polish-and-speed
module: canvas
status: review
priority: medium
depends-on: [T-0106]
---

# T-0107: Selection rectangle; move several boxes at once

## Description

Today a left drag on the background does nothing, and several items can only be selected with Ctrl/Shift-click. A drag on the background draws a selection rectangle; dragging any selected box moves every selected box (and their notes) together.

## Acceptance criteria

- [x] A background drag selects every box and note inside the rectangle (Ctrl/Shift adds to the selection); `Esc` cancels.
- [x] Dragging a selected box moves the whole selection; the move is one edit and one undo step (one batch of `Position` changes), and drawn routes between moved boxes move with them.
- [x] Delete still removes the whole selection; canvas tests cover selecting, adding and moving.

## Notes

- `GestureController` gets the selection. A background drag returns `marquee` (ids of the boxes and notes wholly inside, `additive` with Ctrl/Shift/Cmd); the canvas draws `csd-marquee` meanwhile. A plain click on the background clears the selection when it ends (a click result), so `Esc` during a rectangle keeps the old selection.
- Dragging a selected box (header, body or member row) or a selected note, while more boxes or notes are selected, is `moveGroup`: one `batch` of `moveBox` for every selected box, `moveNote` for selected notes whose box does not move, and `rerouteEdge` for drawn lines with one moved end (D-94, the moved boxes are not obstacles). Lines between moved boxes and notes of moved boxes need no edit: `Draw` routes and `Note` offsets are relative to their box (csd-syntax 4.7, 4.1).
- Selected lines and members don't move by themselves; Delete is unchanged (it already deletes the whole selection, D-176).
- A greyed diagram (text can't be read) still takes no gestures, as before.
- Checked in the dev harness: the rectangle selects WinFactory and MacFactory; dragging one sends one batch with both moves and the two reroutes.

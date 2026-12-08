---
id: T-0060
type: bug
phase: 99-maintenance
module: canvas
status: review
priority: high
depends-on: [T-0059]
---

# T-0060: Line ends on corners, side switching, showing hidden members

## Description

Reported by the user on 2026-12-08 while testing T-0059 in VS Code:

1. Dragging an arrow head sometimes doubles the line end.
2. It is hard to attach a line end to another side.
3. A hidden edge or member cannot be shown again.

## Acceptance criteria

- [x] Outside the box, a dragged end goes to the side the pointer is furthest beyond (D-88).
- [x] A dragged end stays 12 units from the box corners (D-88).
- [x] A box's context menu offers *Show …* for its hidden members (D-89).
- [x] Canvas tests cover both; all suites green.

## Notes

- Cause of 1: the end landed exactly on a corner (`To<ICheckbox>(Side.Top, 0)`); the router's 12-unit approach stub then made a small hook under the arrow head, which looks like a second end.
- Cause of 2: the side was picked by the distance to each side's infinite line, so a pointer beside a corner usually stayed on the old side.
- Cause of 3: hide and show work in the engine; *Show …* entries were only in the background menu (right-click on empty space), which is easy to miss. *No Edge* on a member edge is not hiding: it is undone with *Undo* or in the text (no UI entry; noted for the authoring phase).

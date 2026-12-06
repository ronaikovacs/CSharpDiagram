---
id: T-0035
type: task
phase: 07-module-canvas
module: canvas
status: review
priority: high
depends-on: [T-0034]
---

# T-0035: Gesture controller: boxes, notes, anchors, labels; provisional feedback

## Description

`gestures.ts`: move / resize box, move note, drag a line end along a side, move a role-name label; provisional feedback (D-48); clicks select (D-50).

## Acceptance criteria

- [ ] Each gesture yields the `CanvasEdit` of diagram-contract 5.1 (Vitest).
- [ ] Feedback while dragging follows 5.3; it is dropped on `model` / `editRejected`.

## Notes

## Result

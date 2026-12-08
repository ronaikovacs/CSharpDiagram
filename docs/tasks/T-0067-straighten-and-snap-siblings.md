---
id: T-0067
type: task
phase: 99-maintenance
module: canvas
status: review
priority: medium
depends-on: [T-0066]
---

# T-0067: Straighten lines between overlapping boxes; snap to sibling lines

## Description

Requested by the user on 2026-12-08:

1. A line with two corners whose boxes overlap across it becomes a single straight line, but only when a box or the line's end is moved. (Their alternative, straightening on double-click, was not taken.)
2. Corners snap together for lines with a common start box or a common end box (a start meeting an end does not count).

## Acceptance criteria

- [x] Spec: app-decisions *Route editing*, D-97, D-98.
- [x] Box move: a Z-shaped line (drawn or automatic) or an automatic straight line moved across it becomes straight when the boxes overlap enough and nothing is in the way; otherwise D-94 applies.
- [x] End drag: an end placed where a straight line reaches the facing side sends that line; elsewhere `setAnchor` as before.
- [x] Middle segments and corners snap onto segments of lines sharing the start or end box.
- [x] Tested in routeEditing and gestures tests.

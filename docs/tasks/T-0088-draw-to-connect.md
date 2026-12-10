---
id: T-0088
type: task
phase: 12-adding-members
module: canvas
status: todo
priority: high
depends-on: [T-0082, T-0087]
---

# T-0088: Canvas: connector handle and drop menu with line-ending pictures

## Description

A connector handle on the selected or hovered box; dragging draws a provisional line; dropping on a box opens a menu with pictures of the line endings (D-150). Association kinds open the name/multiplicity popup first (D-151); the inheritance entry sends `addBaseType`.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [ ] Dragging a box still moves it; dropping on empty canvas cancels.
- [ ] Only valid kinds are shown for the pair; self-associations allowed.
- [ ] Gesture tests; checked in the dev harness.

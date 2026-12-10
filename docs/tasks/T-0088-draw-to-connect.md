---
id: T-0088
type: task
phase: 12-adding-members
module: canvas
status: review
priority: high
depends-on: [T-0082, T-0087]
---

# T-0088: Canvas: connector handle and drop menu with line-ending pictures

## Description

A connector handle on the selected or hovered box; dragging draws a provisional line; dropping on a box opens a menu with pictures of the line endings (D-150). Association kinds open the name/multiplicity popup first (D-151); the inheritance entry sends `addBaseType`.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [x] Dragging a box still moves it; dropping on empty canvas cancels.
- [x] Only valid kinds are shown for the pair; self-associations allowed.
- [x] Gesture tests; checked in the dev harness.

## Notes

- `connect.ts` (pure): valid kinds per pair, default member name, `addMember` / `addBaseType`. `GestureController` has a `connect` drag (part `connect`) with a dashed line and the box under it highlighted; a drop on a box gives a `connect` result, elsewhere nothing.
- The handle sits on the right border at the header's middle; CSS shows it while the box is hovered or selected.
- Drop menu: one picture per kind (open arrow, hollow diamond, filled diamond, hollow triangle solid or dashed), names only as tooltips; arrow keys move between them.
- Association kinds open the name/multiplicity popup (name: the target's name made unique, D-151); multiplicity defaults to 1 for association and * for aggregation/composition (D-171). OK sends one `addMember` and waits like the member form.
- Checked in the dev harness: drag from Application to IButton shows the line, the menu offers association, aggregation, composition and implements; composition sends `addMember` with `edgeKind: composition` and `List` multiplicity.

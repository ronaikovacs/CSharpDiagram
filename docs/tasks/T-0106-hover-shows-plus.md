---
id: T-0106
type: task
phase: 15-polish-and-speed
module: canvas
status: review
priority: low
depends-on: []
---

# T-0106: Hovering a box shows its + icons

## Description

Reported by the user (2026-12-12, minor). The **+** icons that add a member (T-0087) are drawn only on a selected box, so adding a member takes a click to select first. The connector handle already shows on hover (`.csd-box:hover .csd-connect`); the + icons should behave the same: shown while the box is hovered or selected.

The wiki already describes it this way (*Getting Started*, step 3).

## Acceptance criteria

- [x] The + icons of a box show while it is hovered, and stay while it is selected; clicking one opens *Add Member* without selecting the box first.
- [x] They are not shown while dragging, placing a type from the palette, or when the diagram is greyed; the SVG export has none.
- [x] Canvas tests cover hover and selection.

## Notes

- The + icons are drawn on every box that takes members; CSS shows them on `.csd-box:hover` and on a selected box, like the connector handle, and hides them (`display: none`) while a drag is shown (`csd-dragging` on the diagram, only during the drag itself, so they don't blink while the edit's result is awaited), while placing a type (`csd-placing`) and when greyed.
- Their shapes have the class `csd-handle-add`, so the export parity test treats them as handles; the SVG export draws none.
- A press on a + of an unselected box now opens *Add Member* (it used to select the box): the icon is visible under the mouse. A touch or pen tap there selects the box instead, because the icon was not shown yet.

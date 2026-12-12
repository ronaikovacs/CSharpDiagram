---
id: T-0106
type: task
phase: 15-polish-and-speed
module: canvas
status: todo
priority: low
depends-on: []
---

# T-0106: Hovering a box shows its + icons

## Description

Reported by the user (2026-12-12, minor). The **+** icons that add a member (T-0087) are drawn only on a selected box, so adding a member takes a click to select first. The connector handle already shows on hover (`.csd-box:hover .csd-connect`); the + icons should behave the same: shown while the box is hovered or selected.

The wiki already describes it this way (*Getting Started*, step 3).

## Acceptance criteria

- [ ] The + icons of a box show while it is hovered, and stay while it is selected; clicking one opens *Add Member* without selecting the box first.
- [ ] They are not shown while dragging, placing a type from the palette, or when the diagram is greyed; the SVG export has none.
- [ ] Canvas tests cover hover and selection.

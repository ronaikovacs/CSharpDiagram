---
id: T-0095
type: task
phase: 13-adding-types
module: canvas
status: todo
priority: high
depends-on: [T-0091, T-0094]
---

# T-0095: Canvas: palette bar, placing mode and name popup

## Description

A palette bar with one button per kind; click a kind, click the canvas, name the type in a popup (D-179).

See [phase 13](../plan/13-adding-types.md).

## Acceptance criteria

- [ ] Escape or the active button cancels placing mode; hidden while greyed.
- [ ] Default name is the kind's label made unique; OK sends `addType` and selects the new box.
- [ ] The popup stays inside the view (as the member form).
- [ ] Tests; checked in the dev harness.

---
id: T-0073
type: task
phase: 11-diagram-authoring
module: canvas
status: review
priority: medium
depends-on: [T-0069]
---

# T-0073: Canvas: Accessibility submenus

## Description

*Accessibility ▸* in the box, member and member line menus, with the four values and the current one checked.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [ ] Submenu entries send `setAccess`; current value checked.
- [ ] Tests in commands; checked by the user.

## Notes

- New text submenu kind in `MenuEntry` (`items`), drawn as a flyout like the colour grid; the current value has a check mark.
- Box, member line and member edge menus; not on interface members or enum literals (D-123). The box menu shows all four values; the engine rejects private/protected on a top-level type with a message (D-124).
- Checked in the dev harness. By the user: in T-0080.

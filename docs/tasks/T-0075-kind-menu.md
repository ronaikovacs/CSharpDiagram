---
id: T-0075
type: task
phase: 11-diagram-authoring
module: canvas
status: review
priority: medium
depends-on: [T-0069]
---

# T-0075: Canvas: Kind submenu

## Description

*Kind ▸* in the box menu lists the seven kinds with the current one checked; picking one sends `setTypeKind`.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [ ] Not shown for enums and delegates.
- [ ] Tests in commands; checked by the user.

## Notes

- *Kind ▸* in the box menu when the box has a `shape` (not enums or delegates), current one checked (D-129).
- Checked in the dev harness. By the user: in T-0080.

---
id: T-0099
type: task
phase: 14-renaming-and-constructors
module: editing
status: todo
priority: high
depends-on: [T-0098]
---

# T-0099: Engine: renameType

## Description

Rename the type, its parts and constructors, and every reference in the file that resolves to it (D-183).

See [phase 14](../plan/14-renaming-and-constructors.md).

## Acceptance criteria

- [ ] References renamed by resolution, not by text (a member or type of another namespace with the same name stays).
- [ ] `invalidEdit` for bad or clashing names; `renamed` lists all changed ids.
- [ ] Unit tests and a golden case.

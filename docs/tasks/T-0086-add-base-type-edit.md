---
id: T-0086
type: task
phase: 12-adding-members
module: editing
status: todo
priority: medium
depends-on: [T-0082]
---

# T-0086: Engine: addBaseType

## Description

Add a base type or interface to a type's base list (D-152).

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [ ] A class base only when the type has none (and comes first in the list); never on a struct, enum, static class or interface for a class base.
- [ ] Interfaces on classes, structs, records and interfaces; no duplicates; no cycles.
- [ ] Unit tests and golden edit cases.

---
id: T-0084
type: task
phase: 12-adding-members
module: editing
status: todo
priority: high
depends-on: [T-0082]
---

# T-0084: Engine: addMember

## Description

Write a new member declaration from a `MemberSpec`, placed after the last member of the same kind (D-148), with the kind attribute when `edgeKind` is aggregation or composition. Report the new ids in `EditResult.added`.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [ ] Name checked like `renameMember` (identifier, clashes); type checked to parse as C#; invalid specs rejected with a message.
- [ ] Interface members without access modifier; static class members static; enum literals.
- [ ] Multiplicity applied to the type as `setMultiplicity` does.
- [ ] Unit tests and golden edit cases.

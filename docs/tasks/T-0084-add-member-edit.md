---
id: T-0084
type: task
phase: 12-adding-members
module: editing
status: review
priority: high
depends-on: [T-0082]
---

# T-0084: Engine: addMember

## Description

Write a new member declaration from a `MemberSpec`, placed after the last member of the same kind (D-148), with the kind attribute when `edgeKind` is aggregation or composition. Report the new ids in `EditResult.added`.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [x] Name checked like `renameMember` (identifier, clashes); type checked to parse as C#; invalid specs rejected with a message.
- [x] Interface members without access modifier; static class members static; enum literals.
- [x] Multiplicity applied to the type as `setMultiplicity` does.
- [x] Unit tests and golden edit cases.

## Notes

- `MemberWriter` (checks and declaration text, shared with T-0085) and `AddMemberHandler` (placement). `Additions` computes `EditResult.added` by comparing member ids before and after, plus the new members' edges.
- Placement: after the last member of the same kind in the first part, else at the end of the body; one-line bodies stay on one line; `record R(int X);` gets a body; enum literals follow the enum's layout and trailing comma.
- Overloads: a method with the same parameter types is found by parsing the result (two members with one id).
- `List<T>` is written without adding `using System.Collections.Generic;` (as `setMultiplicity` does); the diagram reads collections by name.

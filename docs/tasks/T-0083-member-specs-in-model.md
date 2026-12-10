---
id: T-0083
type: task
phase: 12-adding-members
module: diagram
status: review
priority: high
depends-on: [T-0082]
---

# T-0083: Diagram: member specs, member kinds and type names in the model

## Description

Fill the new model fields: the current `MemberSpec` of each editable member (box rows and member edges), the member kinds each box allows, and the type names written in the file.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [x] `spec` is absent for synthesized members and record primary-constructor parameters.
- [x] `memberKinds`: enum → literal only; interface → no field; static class → as a class (members forced static by the edit).
- [x] `typeNames`: declared and used types, sorted, without duplicates; fixtures regenerated.
- [x] Tests.

## Notes

- `MemberDecl.Modifiers` (Model) carries the modifier keywords, because Diagram may not use Roslyn.
- `AuthoringState.Spec`, `MemberKinds`, `TypeNames` fill the model; specs on box rows and member edges.
- No spec for synthesized members, record parameters, explicit interface implementations, partial members, constructors, operators, indexers (D-159, D-161).
- `typeNames`: declared types plus the unwrapped targets of member, return and parameter types (so `List<Line>` gives `Line`); `void` left out.
- AbstractFactory model fixture regenerated.

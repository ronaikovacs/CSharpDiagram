---
id: T-0083
type: task
phase: 12-adding-members
module: diagram
status: todo
priority: high
depends-on: [T-0082]
---

# T-0083: Diagram: member specs, member kinds and type names in the model

## Description

Fill the new model fields: the current `MemberSpec` of each editable member (box rows and member edges), the member kinds each box allows, and the type names written in the file.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [ ] `spec` is absent for synthesized members and record primary-constructor parameters.
- [ ] `memberKinds`: enum → literal only; interface → no field; static class → as a class (members forced static by the edit).
- [ ] `typeNames`: declared and used types, sorted, without duplicates; fixtures regenerated.
- [ ] Tests.

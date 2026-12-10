---
id: T-0085
type: task
phase: 12-adding-members
module: editing
status: review
priority: high
depends-on: [T-0082]
---

# T-0085: Engine: editMember and deleteMember

## Description

`editMember` rewrites a declaration from a `MemberSpec`, keeping attributes, doc comments and layout attributes; renames and id changes (e.g. method parameters) are reported as `renamed`. `deleteMember` removes a declaration with its attributes and doc comment.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [x] Changing kind (field ↔ property) keeps name, type and attributes that still apply.
- [x] Deleting one variable of a multi-variable field keeps the others.
- [x] Rejected for synthesized members and record parameters.
- [x] Unit tests and golden edit cases.

## Notes

- `EditMemberHandler`: `editMember` replaces the declaration from its modifiers to its end, so the doc comment and attribute lists stay. Kept while the kind stays the same (D-161): initializers, `const`, other modifiers, accessor lists and expression bodies (unless `accessors` changes), method type parameters, constraints, bodies and, per parameter name, modifiers, attributes and defaults.
- A field declaring several variables is split; attributes are copied to the new declaration.
- `deleteMember` removes the declaration with its doc comment and attributes; one variable or enum literal with its separator; on a one-line body only the declaration.
- `renamed` for `editMember`: old id paired with the one new id in its type, edges paired by kind, notes by index.

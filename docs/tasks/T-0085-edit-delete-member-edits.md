---
id: T-0085
type: task
phase: 12-adding-members
module: editing
status: todo
priority: high
depends-on: [T-0082]
---

# T-0085: Engine: editMember and deleteMember

## Description

`editMember` rewrites a declaration from a `MemberSpec`, keeping attributes, doc comments and layout attributes; renames and id changes (e.g. method parameters) are reported as `renamed`. `deleteMember` removes a declaration with its attributes and doc comment.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [ ] Changing kind (field ↔ property) keeps name, type and attributes that still apply.
- [ ] Deleting one variable of a multi-variable field keeps the others.
- [ ] Rejected for synthesized members and record parameters.
- [ ] Unit tests and golden edit cases.

---
id: T-0093
type: task
phase: 13-adding-types
module: editing
status: todo
priority: high
depends-on: [T-0091]
---

# T-0093: Engine: `deleteType` and `removeBaseType`

## Description

Remove a type (all partial parts, attributes, doc comment, nested types) and its mentions in other base lists (D-178); remove one base from a base list (D-177).

See [phase 13](../plan/13-adding-types.md).

## Acceptance criteria

- [ ] An emptied base list loses its `:`; separators and trivia stay tidy.
- [ ] Record primary-constructor base arguments go with the base.
- [ ] Members typed with the deleted type stay unchanged.
- [ ] `invalidEdit` for unknown ids or a base not in the list.

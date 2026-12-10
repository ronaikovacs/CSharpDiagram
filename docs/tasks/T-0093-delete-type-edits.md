---
id: T-0093
type: task
phase: 13-adding-types
module: editing
status: review
priority: high
depends-on: [T-0091]
---

# T-0093: Engine: `deleteType` and `removeBaseType`

## Description

Remove a type (all partial parts, attributes, doc comment, nested types) and its mentions in other base lists (D-178); remove one base from a base list (D-177).

See [phase 13](../plan/13-adding-types.md).

## Acceptance criteria

- [x] An emptied base list loses its `:`; separators and trivia stay tidy.
- [x] Record primary-constructor base arguments go with the base.
- [x] Members typed with the deleted type stay unchanged.
- [x] Partial types (all parts), nested types (their base-list mentions too), delegates.
- [x] Qualified, `global::`, aliased and generic (`IRepo<Order>`) base entries; two entries of one generic box removed one at a time by edge id.
- [x] Type-level `From` / `To` / `Draw` for the removed target go too.
- [x] `invalidEdit` for unknown ids or edges that are not generalization / realization.

## Notes

- `BaseLists.Remove` drops the matching entries of one type on every part (one change per run of entries, so kept separators stay) and the type-level `From` / `To` / `Draw` whose target matches the same test.
- `removeBaseType` matches the edge's written entry, or one resolving to the same box with the same type arguments (other parts, other spellings, aliases).
- `deleteType` first clears base entries naming the type or its nested types in all other types, then removes each part as whole lines with its doc comment and one blank line next to it. Ordinary comments above stay.
- Golden cases `removeBaseType` and `deleteType` added on the AbstractFactory fixture.
- Review fixes: routing whose type arguments are spelled differently goes with its base; a deleted last type takes the blank line above it; a type sharing a line takes its separating spaces; CRLF, struct/interface and comment-in-list cases tested.

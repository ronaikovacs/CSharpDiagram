---
id: T-0092
type: task
phase: 13-adding-types
module: editing
status: review
priority: high
depends-on: [T-0091]
---

# T-0092: Engine: `addType`

## Description

Write an empty `public` declaration of the chosen kind with `[Position(x, y)]`, placed per D-180.

See [phase 13](../plan/13-adding-types.md).

## Acceptance criteria

- [x] Every `NewTypeShape` writes the right keyword and modifiers.
- [x] Placement: file-scoped namespace, block namespace, no namespace, empty file.
- [x] A type named `Position` gets `[Csd.Position(…)]`; other attribute names (`Note`) keep `[Position(…)]`.
- [x] `invalidEdit` for a bad identifier (keyword, `@`) or a clash with a non-generic type in the namespace (a generic one of the same name is fine); `added` has the new box id.
- [x] Undo is one step (single text change).

## Notes

- `TypeHandlers.Add` inserts the declaration after the last top-level type (its line's indentation), then writes `Position` with `AttributeWriter`, which qualifies it and adds `using Csd;` if missing. With a missing `using` the result has two text changes; the host still applies them as one undo step.
- A blank file is replaced by the declaration; with no type, the declaration goes at the end after one blank line.
- `Additions` now also reports new type ids (`added`), for `addType` alone and in batches.
- Spec wording made exact: only a type named `Position` needs `[Csd.Position(…)]` for its own attribute (csd-syntax 4.1); `using Csd;` is added as for every diagram attribute.
- Golden case `addType` added on the AbstractFactory fixture.
- Review fixes: code after the last type on its line (a namespace's `}`, a block comment) stays after the new type; a type left open gives `unreadableText` instead of an internal error; `record`, `required`, `file`, `scoped`, `var`, `dynamic` and `_` are refused; trailing blank lines are replaced.
- Not fixed (pre-existing, `AttributeWriter`): a model type named `Csd` makes `Csd.Position` ambiguous for an IDE; csd-syntax 4.1 does not cover it.

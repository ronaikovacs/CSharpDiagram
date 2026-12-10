---
id: T-0092
type: task
phase: 13-adding-types
module: editing
status: todo
priority: high
depends-on: [T-0091]
---

# T-0092: Engine: `addType`

## Description

Write an empty `public` declaration of the chosen kind with `[Position(x, y)]`, placed per D-180.

See [phase 13](../plan/13-adding-types.md).

## Acceptance criteria

- [ ] Every `NewTypeShape` writes the right keyword and modifiers.
- [ ] Placement: file-scoped namespace, block namespace, no namespace, empty file.
- [ ] `invalidEdit` for a bad identifier or a clash in the namespace; `added` has the new box id.
- [ ] Undo is one step (single text change).

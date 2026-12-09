---
id: T-0074
type: task
phase: 11-diagram-authoring
module: editing, diagram
status: review
priority: medium
depends-on: [T-0069]
---

# T-0074: Engine: setTypeKind

## Description

Change a type's keyword and modifiers among class, abstract class, static class, interface, struct, record, record struct (D-103). Members stay as they are. The model reports each box's kind, including `abstract` / `static`.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [x] Each pair of kinds converts; attributes, comments, base list and members kept.
- [x] Record ↔ record struct and class ↔ record keep primary-constructor-free declarations valid for the parser.
- [x] Golden edit tests.

## Notes

- `KindHandlers.SetTypeKind` on every part; `abstract` / `static` added before `partial` (or the keyword); `sealed`, `readonly`, `ref` dropped where the new kind does not allow them (D-127).
- Primary constructors are kept (class, struct and record allow them); interface and static class are rejected for them, interface also for a type without a body (D-128).

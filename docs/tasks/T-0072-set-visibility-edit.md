---
id: T-0072
type: task
phase: 11-diagram-authoring
module: editing, diagram
status: review
priority: medium
depends-on: [T-0069]
---

# T-0072: Engine: setAccess

## Description

`setAccess` rewrites the C# access modifiers of a type or member (D-107). The model reports the access of boxes and member lines, using the C# default when no modifier is written (e.g. interface members are public).

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [x] `public` / `private` / `protected` / `internal` replace the existing access modifiers; other modifiers (`static`, `abstract`, `readonly` …) are kept in place.
- [x] Works for nested types and for members drawn as lines.
- [x] Golden edit tests.

## Notes

- `AccessHandlers.SetAccess`: the first access keyword is replaced, extra ones removed; none written → inserted before the other modifiers (D-125).
- Rejected: `protectedInternal` / `privateProtected`, interface members, enum literals, operators, static constructors, explicit interface implementations, synthesized members, private/protected top-level types, protected in a struct or static class (D-123).
- A field declaring several variables changes for all of them (D-122).
- The model's `access` fields came with T-0069.

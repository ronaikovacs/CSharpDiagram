---
id: T-0072
type: task
phase: 11-diagram-authoring
module: editing, diagram
status: todo
priority: medium
depends-on: [T-0069]
---

# T-0072: Engine: setAccess

## Description

`setAccess` rewrites the C# access modifiers of a type or member (D-107). The model reports the access of boxes and member lines, using the C# default when no modifier is written (e.g. interface members are public).

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [ ] `public` / `private` / `protected` / `internal` replace the existing access modifiers; other modifiers (`static`, `abstract`, `readonly` …) are kept in place.
- [ ] Works for nested types and for members drawn as lines.
- [ ] Golden edit tests.

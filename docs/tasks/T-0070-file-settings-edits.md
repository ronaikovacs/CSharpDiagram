---
id: T-0070
type: task
phase: 11-diagram-authoring
module: editing, diagram
status: todo
priority: high
depends-on: [T-0069]
---

# T-0070: Engine: file settings edits

## Description

Handlers for `setTitle`, `setMemberStyle`, `setDependencies` and `setScope` on `[diagram: …]`; the model reports the current file settings, and whether dependency attributes exist on types, methods or parameters (D-104). The model fields are built in the Diagram module.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [ ] Each edit adds, changes or removes only its attribute; formatting and comments kept.
- [ ] `setDependencies` writes one `ShowDependencies(A | B)` and removes a file-level `HideDependencies`.
- [ ] Golden edit tests and model tests.

---
id: T-0070
type: task
phase: 11-diagram-authoring
module: editing, diagram
status: review
priority: high
depends-on: [T-0069]
---

# T-0070: Engine: file settings edits

## Description

Handlers for `setTitle`, `setMemberStyle`, `setDependencies` and `setScope` on `[diagram: …]`; the model reports the current file settings, and whether dependency attributes exist on types, methods or parameters (D-104). The model fields are built in the Diagram module.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [x] Each edit adds, changes or removes only its attribute; formatting and comments kept.
- [x] `setDependencies` writes one `ShowDependencies(A | B)` and removes a file-level `HideDependencies`.
- [x] Golden edit tests and model tests.

## Notes

- `AttributeWriter.SetFileSetting`: an attribute already in the first list keeps its place; otherwise it moves there (D-116).
- `ShowDependencies` lists sources in a fixed order (Parameter, ReturnType, ConstructorParameter, GenericConstraint, BaseTypeArgument, EventType), whatever the edit's order (D-117).
- Blank `Include` / `Exclude` patterns are `invalidEdit` (D-118).
- The model fields came with T-0069 (`AuthoringState`); `SettingsEditTests.TheModelReportsTheFileSettings` covers `HideDependencies` subtraction and `scopedDependencies`.

---
id: T-0077
type: task
phase: 11-diagram-authoring
module: canvas
status: todo
priority: high
depends-on: [T-0069]
---

# T-0077: Canvas: member line popup

## Description

Double-clicking a member line's role name or multiplicity opens a small popup: the member name and a 1 / 0..1 / * choice (D-100). OK sends `renameMember` and/or `setMultiplicity` as one `batch`. Double-clicking the line itself keeps straightening it (D-97).

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [ ] Opens only on member lines; Enter confirms, Escape cancels.
- [ ] Shows the current multiplicity (also values like `1..*`); the choice is hidden when the model says it cannot be changed.
- [ ] After a rename the selection moves to the new ids from the edit result.
- [ ] Gesture and canvas tests; checked by the user.

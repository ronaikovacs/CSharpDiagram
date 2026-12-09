---
id: T-0077
type: task
phase: 11-diagram-authoring
module: canvas
status: review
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

## Notes

- Multiplicity labels of member edges are hit targets now (`multiplicity`, not draggable) (D-138).
- Double-click on the role name or the multiplicity → popup with the name (from the member id, not the label text) and 1 / 0..1 / *; an explicit `1..*` shows none checked; disabled for qualified associations (D-137).
- OK sends one edit, or a batch with `setMultiplicity` before `renameMember`.
- Checked in the dev harness (rename sent). By the user: in T-0080.

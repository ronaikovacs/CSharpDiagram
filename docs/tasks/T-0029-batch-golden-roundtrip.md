---
id: T-0029
type: task
phase: 05-module-editing
module: editing
status: review
priority: high
depends-on: [T-0026, T-0028]
---

# T-0029: `batch`, golden edit fixtures, round trip through Diagram

## Description

`batch` (D-36). Golden edit tests: `tests/fixtures/*.edits.json` (text file + list of edits + expected text). Round-trip test: apply the returned edits, render again, check the intended change in the model.

## Acceptance criteria

- [x] `batch` gives one non-overlapping `TextEdit[]`; a failing sub-edit fails the batch with no edits.
- [x] At least one golden fixture per edit kind on AbstractFactory.
- [x] Round trip through Diagram for every edit kind.

## Notes

## Result
`batch` folds the edits in `Handlers.Apply` (D-36); one `TextDiff` from the original text. `tests/fixtures/AbstractFactory.edits.json`: 19 cases covering all 17 kinds (generated with `CSD_UPDATE_GOLDEN=1`; each diff reviewed). `GoldenEditTests`: golden text, round trip through Diagram per case, batch rules.
Follow-ups (non-blocking): a jog in the middle of a detour can still keep one extra segment (router adds its own jog at the joint); the golden `show` case is a hide-then-show batch (the fixture has no hidden element).

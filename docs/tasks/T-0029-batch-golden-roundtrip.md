---
id: T-0029
type: task
phase: 05-module-editing
module: editing
status: todo
priority: high
depends-on: [T-0026, T-0028]
---

# T-0029: `batch`, golden edit fixtures, round trip through Diagram

## Description

`batch` (D-36). Golden edit tests: `tests/fixtures/*.edits.json` (text file + list of edits + expected text). Round-trip test: apply the returned edits, render again, check the intended change in the model.

## Acceptance criteria

- [ ] `batch` gives one non-overlapping `TextEdit[]`; a failing sub-edit fails the batch with no edits.
- [ ] At least one golden fixture per edit kind on AbstractFactory.
- [ ] Round trip through Diagram for every edit kind.

## Notes

## Result

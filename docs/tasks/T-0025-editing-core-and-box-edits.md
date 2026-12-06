---
id: T-0025
type: task
phase: 05-module-editing
module: editing
status: doing
priority: high
depends-on: []
---

# T-0025: Edit applier, context, attribute writer, text diff, box edits

## Description

Public `EditApplier`, `EditOutcome`, `EditError` (phase doc *Contract*). `EditContext` (one parse and one render), `IEditHandler` dispatch, `AttributeWriter` from spike T-0002 (set/replace/remove, add to list or new list, file level, `using Csd;`, qualified names on clashes), `Coordinates` (rounding, grid), `TextDiff`. Handlers: `moveBox`, `resizeBox`, `resetSize`, `setCollapsed`, `setColor`.

## Acceptance criteria

- [x] Each box edit has tests: text + edit → expected text, including adding to an existing list, a new list after a doc comment, removing the last attribute of a list (line removed), CRLF files, multi-line lists.
- [x] Formatting and comments outside the changed attribute are unchanged; results parse without new diagnostics.
- [x] Unknown ids give `invalidEdit`; text without a model gives `unreadableText`.
- [x] `TextDiff` returns non-overlapping, sorted edits that turn the original into the final text (property test).

## Notes

## Result

`EditApplier`, `EditOutcome`, `EditError`; `Editing.Internal`: `EditContext`, `Handlers`, `BoxHandlers`, `AttributeWriter`, `Coordinates`, `TextDiff`, `EditFailure`, `Owner`. Tests in `tests/Csd.Core.Tests/Editing/`.

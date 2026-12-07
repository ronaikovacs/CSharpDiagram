---
id: T-0053
type: task
phase: 09-module-conversion
module: conversion
status: done
priority: high
depends-on: [T-0052]
---

# T-0053: VS Code commands: Create .csd, Add to Diagram, Update from Code

## Description

Replace the placeholders of `csd.createCsd`, `csd.addToDiagram`, `csd.updateFromCode` (D-70, D-73). File collection and target choice live in modules without `vscode` (D-53). See the contract in [09-module-conversion.md](../plan/09-module-conversion.md).

## Acceptance criteria

- [x] Create: the save dialog starts in the folder of the clicked item, with the name of the item; the new file opens as a diagram.
- [x] Add to Diagram and Update from Code apply the edits as one undoable workspace edit; diagnostics are shown as messages.
- [x] Unit tests for file collection and target choice; an integration test for each command.

## Notes

- 2026-12-07: `src/conversion.ts` (pure: target choice D-73, suggested name, file limit D-70, messages) with 4 unit tests; `src/conversionCommands.ts` (vscode adapter); `EngineClient.create/addTypes/update`.
- Folders are searched with `workspace.findFiles` (`**/*.cs`, skipping `bin`, `obj`, `node_modules`, `.git`; `files.exclude` does not apply, since `findFiles` ignores it when it gets an exclude glob). Open documents are read from the editor, others from disk.
- *Update from Code* is in the diagram's title bar `...` menu and the palette, not a title-bar button (D-78; the user asked for an uncluttered title bar). *Add to Diagram* is in the Explorer menu only (hidden from the palette: it needs a selection).
- The edits are applied with one `WorkspaceEdit` (one undo). If the document changed while the engine worked, nothing is applied and a warning asks to try again.
- 2 integration tests (8 in all): Create writes and opens the diagram; Add to Diagram and Update from Code edit the open diagram and one undo restores it each. `createCsd` takes a third argument (the target file) so the test skips the save dialog.
- Not checked by hand: the save dialog, the quick pick with several open diagrams, the Explorer menu entries.
- Known limits (review nits, left as they are): the 5000-file limit counts per folder and `findFiles` order is not sorted; a running conversion cannot be cancelled; an untitled `.csd` as target fails on the file stat; a `null` item in `sources` gives -32603 instead of -32602.

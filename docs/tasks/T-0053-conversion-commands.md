---
id: T-0053
type: task
phase: 09-module-conversion
module: conversion
status: todo
priority: high
depends-on: [T-0052]
---

# T-0053: VS Code commands: Create .csd, Add to Diagram, Update from Code

## Description

Replace the placeholders of `csd.createCsd`, `csd.addToDiagram`, `csd.updateFromCode` (D-70, D-73). File collection and target choice live in modules without `vscode` (D-53). See the contract in [09-module-conversion.md](../plan/09-module-conversion.md).

## Acceptance criteria

- [ ] Create: the save dialog starts in the folder of the clicked item, with the name of the item; the new file opens as a diagram.
- [ ] Add to Diagram and Update from Code apply the edits as one undoable workspace edit; diagnostics are shown as messages.
- [ ] Unit tests for file collection and target choice; an integration test for each command.

## Notes

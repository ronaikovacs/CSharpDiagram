---
id: T-0045
type: task
phase: 08-module-vscode
module: vscode
status: todo
priority: medium
depends-on: [T-0042]
---

# T-0045: `DiagnosticsPublisher`

## Description

Publish engine diagnostics for every open `csd` text document in a `DiagnosticCollection` (ADR 0008, D-54): render on open and on change (debounced 150 ms), clear on close. Map contract `Range` / severity to VS Code. Works with or without an open diagram.

## Acceptance criteria

- [ ] A syntax error in a `.csd` shows in Problems with the right range; fixing it clears it.
- [ ] Closing the document clears its diagnostics.
- [ ] Mapping of ranges and severities tested in Vitest (pure function).

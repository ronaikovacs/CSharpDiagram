---
id: T-0080
type: chore
phase: 11-diagram-authoring
module: vscode
status: done
priority: medium
depends-on: [T-0070, T-0071, T-0072, T-0073, T-0074, T-0075, T-0076, T-0077, T-0078, T-0079, T-0081]
---

# T-0080: End-to-end check in VS Code and release

## Description

Run every phase 11 feature in the Extension Development Host on the example and a fresh `.csd`, then release with the user's go-ahead.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [x] Every *Scope* row marked "Yes" changed from the diagram, with undo, in VS Code.
- [x] Phase signed off by the user (2026-12-10); version bumped and released as 0.2.0, together with T-0090 and the phase 12 work on main.

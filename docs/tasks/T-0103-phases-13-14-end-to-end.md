---
id: T-0103
type: chore
phase: 14-renaming-and-constructors
module: vscode
status: done
priority: medium
depends-on: [T-0097, T-0099, T-0100, T-0101, T-0102]
---

# T-0103: End-to-end check of phases 13 and 14 in VS Code, and release

## Description

Every *Scope* row of phases 13 and 14 in VS Code, with undo, on the example and a new file; then one release with the user's go-ahead (D-187).

## Acceptance criteria

- [x] Every *Scope* row of phases 13 and 14 works from the diagram, with undo, in VS Code.
- [x] Both phases signed off by the user; version bumped and released.

## Notes

- 2026-12-11: the user checked phases 13 and 14 in VS Code ("All works, release") with the build from main after #83, on the examples and a new file. Both phases signed off; released as v0.3.0.

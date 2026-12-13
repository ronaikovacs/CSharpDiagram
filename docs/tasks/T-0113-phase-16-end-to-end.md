---
id: T-0113
type: review
phase: 16-layout-and-growing
module: vscode
status: done
priority: medium
depends-on: [T-0110, T-0111, T-0112]
---

# T-0113: End-to-end check of phase 16 in VS Code, and release 0.5.0

## Description

Every *Scope* row of phase 16 in VS Code, with undo, on the examples and a big file; then release 0.5.0 with the user's go-ahead.

## Acceptance criteria

- [x] Every *Scope* row of phase 16 works in VS Code, checked by the user.
- [x] Phase signed off; version bumped and released.

## Notes

- 2026-12-13: the first check build carried an engine built before T-0110 (local packaging doesn't rebuild the engine; the release workflow does), so arranging failed with "unrecognized type discriminator 'arrange'". Rebuilt and reinstalled.
- 2026-12-13: the user checked phase 16 in VS Code ("All works, release"): Arrange All, Arrange Selection, undo, Add Referenced Type…. Phase signed off; released as v0.5.0.

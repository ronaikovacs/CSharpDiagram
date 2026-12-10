---
id: T-0089
type: chore
phase: 12-adding-members
module: vscode
status: done
priority: medium
depends-on: [T-0083, T-0084, T-0085, T-0086, T-0087, T-0088]
---

# T-0089: End-to-end check in VS Code and release

## Description

Run every phase 12 feature in VS Code on the example and a fresh `.csd`, then release with the user's go-ahead.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [x] Every *Scope* row works from the diagram, with undo, in VS Code.
- [x] Phase signed off by the user; version bumped and released.

## Notes

- 2026-12-10: the phase 12 features shipped in v0.2.0 (released with T-0090). The user checked them in VS Code and signed the phase off.
- Found in the check and fixed: the member form could end below the view, leaving its buttons unreachable and Enter dead after *Add parameter* (#69); a locally packaged VSIX bundled a stale `dist/` (#70, `vscode:prepublish` now builds). These fixes are on main, not yet in a release.

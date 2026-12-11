---
id: T-0096
type: chore
phase: 13-adding-types
module: vscode
status: done
priority: medium
depends-on: [T-0092, T-0093, T-0094, T-0095]
---

# T-0096: End-to-end check in VS Code and release

## Description

Run every phase 13 feature in VS Code on the example and a fresh `.csd`, then release with the user's go-ahead.

See [phase 13](../plan/13-adding-types.md).

## Acceptance criteria

- [ ] Every *Scope* row works from the diagram, with undo, in VS Code.
- [ ] Phase signed off by the user; version bumped and released.

## Notes

- 2026-12-11: the user's first look in VS Code gave feedback that became T-0097 (palette) and phase 14. The full check and the release move to [T-0103](T-0103-phases-13-14-end-to-end.md): one release for phases 13 and 14 (D-187).
- Slow loading: the engine starts and renders the example in about 0.6 s and the runtime lookup takes 0.15 s; in the VS Code log the diagram editor was only asked for about 7 s after the window opened (VS Code starting its other extensions).

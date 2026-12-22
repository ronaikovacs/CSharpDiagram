---
id: T-0148
type: task
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: done
priority: high
depends-on: [T-0142, T-0143, T-0144, T-0145, T-0147]
---

# T-0148: Check the release VSIX (user)

## Description

The user installs the release VSIX (from the dry run) and tries every command.

## Acceptance criteria

- [x] Every command works as in VS Code, or the difference is documented.

## Notes

- Signed off by the user on 2026-12-22 ("Yes, all work"), after two rounds on B-0002 (generated files missing from an older project).
- Checked with a VSIX built locally from the same code, not the dry run's file.
- Still open: the Visual Studio screenshots for the Marketplace page (D-216, T-0145), and why Extension Manager shows no licence for a locally installed VSIX (look again once it is published).

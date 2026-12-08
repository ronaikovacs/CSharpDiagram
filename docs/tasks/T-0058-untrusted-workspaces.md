---
id: T-0058
type: bug
phase: 99-maintenance
module: vscode
status: review
priority: high
depends-on: []
---

# T-0058: Extension inactive in untrusted folders

## Description

Found when testing the v0.1.0 VSIX in a clean profile: in Restricted Mode (a folder VS Code does not trust, the default for a new download) the extension did not run; a `.csd` opened as plain text with no hint. Fix: declare full support for untrusted workspaces (D-84).

## Acceptance criteria

- [x] In a clean profile with an untrusted folder, a `.csd` opens as a diagram and the engine starts.
- [x] No setting lets a workspace choose a program to run (checked: only `csd.typeLevelEdgeForm`, `csd.routes.*`, `csd.grid`).

## Notes

- Any future setting that names a path or program must be restricted (`restrictedConfigurations`) or this decision revisited.
- Checked by hand 2026-12-08 with a locally packaged VSIX in a clean profile: untrusted folder, *Reveal in Diagram* draws the diagram; a second window opened the `.csd` directly as a diagram. The first window after install opening as text is T-0046's known limit.

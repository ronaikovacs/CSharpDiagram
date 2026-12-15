---
id: T-0119
type: task
phase: 18-public-release
module: vscode
status: review
priority: high
depends-on: []
---

# T-0119: Third-party notices

## Description

List every package bundled into the VSIX (the engine's NuGet packages and the bundled npm packages) with its licence in `packages/vscode/THIRD-PARTY-NOTICES.md`. The project's own `LICENSE` and the `license` field follow decision 1 (T-0126).

## Acceptance criteria

- [x] Every DLL in `engine/` and every bundled npm package is listed with licence and link.
- [x] The notices file is in the VSIX.

## Notes

- `packages/vscode/THIRD-PARTY-NOTICES.md`: all 25 engine packages (from `Csd.Engine.deps.json`) and the one bundled npm package (`vscode-jsonrpc`); all MIT. In the VSIX (`vsce ls`).
- The project's own `LICENSE` waits for decision 1 (T-0126); the criteria above do not cover it.

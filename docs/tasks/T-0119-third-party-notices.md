---
id: T-0119
type: task
phase: 18-public-release
module: vscode
status: todo
priority: high
depends-on: []
---

# T-0119: Third-party notices

## Description

List every package bundled into the VSIX (the engine's NuGet packages and the bundled npm packages) with its licence in `packages/vscode/THIRD-PARTY-NOTICES.md`. The project's own `LICENSE` and the `license` field follow decision 1 (T-0126).

## Acceptance criteria

- [ ] Every DLL in `engine/` and every bundled npm package is listed with licence and link.
- [ ] The notices file is in the VSIX.

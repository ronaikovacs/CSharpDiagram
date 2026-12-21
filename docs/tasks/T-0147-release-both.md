---
id: T-0147
type: task
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: review
priority: high
depends-on: [T-0145]
---

# T-0147: Release workflow for both extensions

## Description

One tag builds both extensions (VS Code on Linux, Visual Studio on Windows), checks they carry the same version, publishes both with OIDC, and attaches both VSIX files to the GitHub release.

## Acceptance criteria

- [ ] A dry run (no publish) builds both packages from a tag on a fork branch or with publishing disabled.
- [ ] No stored token.

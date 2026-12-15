---
id: T-0125
type: task
phase: 18-public-release
module: ci
status: review
priority: high
depends-on: [T-0121]
---

# T-0125: Release workflow publishes

## Description

On a stable `v*` tag the release workflow publishes the attached VSIX to the Marketplace when `VSCE_PAT` exists and to Open VSX when `OVSX_PAT` exists; pre-release tags and missing secrets skip publishing.

## Acceptance criteria

- [ ] A dry run (manual run) shows the steps skipped without secrets.
- [ ] Pre-release tags never publish.

## Notes

- Two steps after *Create the GitHub release*, only on tags without `-`: `vsce publish --packagePath` (secret `VSCE_PAT`) and `ovsx publish` (secret `OVSX_PAT`, `ovsx` added as a dev dependency of `csd-vscode`). A missing secret logs a notice and skips; so decision 4 (Open VSX) is simply whether the user adds `OVSX_PAT`.
- They publish the same VSIX that was attached to the GitHub release.
- **D-207** (night decision): no Marketplace pre-release channel; `-` tags stay GitHub-only pre-releases.

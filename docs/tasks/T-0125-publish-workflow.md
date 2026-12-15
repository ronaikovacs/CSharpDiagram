---
id: T-0125
type: task
phase: 18-public-release
module: ci
status: todo
priority: high
depends-on: [T-0121]
---

# T-0125: Release workflow publishes

## Description

On a stable `v*` tag the release workflow publishes the attached VSIX to the Marketplace when `VSCE_PAT` exists and to Open VSX when `OVSX_PAT` exists; pre-release tags and missing secrets skip publishing.

## Acceptance criteria

- [ ] A dry run (manual run) shows the steps skipped without secrets.
- [ ] Pre-release tags never publish.

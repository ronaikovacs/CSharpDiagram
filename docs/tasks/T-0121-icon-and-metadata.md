---
id: T-0121
type: task
phase: 18-public-release
module: vscode
status: todo
priority: medium
depends-on: []
---

# T-0121: Icon and Marketplace fields

## Description

A 128×128 PNG icon (drafts for the user to pick), `galleryBanner`, `keywords`, `repository`, `bugs`, `homepage` in `package.json`.

## Acceptance criteria

- [ ] `vsce package` runs without `--allow-missing-repository`.
- [ ] Icon shows in the VSIX.

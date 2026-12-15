---
id: T-0121
type: task
phase: 18-public-release
module: vscode
status: review
priority: medium
depends-on: []
---

# T-0121: Icon and Marketplace fields

## Description

A 128×128 PNG icon (drafts for the user to pick), `galleryBanner`, `keywords`, `repository`, `bugs`, `homepage` in `package.json`.

## Acceptance criteria

- [x] `vsce package` runs without `--allow-missing-repository`.
- [x] Icon shows in the VSIX.

## Notes

- Three drafts in `docs/reports/img/2026-12-15-icon-{a,b,c}.png`; **D-205** (night decision): draft A (class boxes with an inheritance arrow, purple), because it shows a diagram without using the C# logo. The user can pick another; the source is `images/icon.svg` (not packaged).
- `galleryBanner` purple, dark theme; keywords; `repository`, `bugs`, `homepage` (wiki on GitHub). The release workflow no longer passes `--allow-missing-repository`.
- Review: added `*.vsix` to `.vscodeignore`; `vsce` ignores `repository.directory`, so the release workflow passes `--baseContentUrl`/`--baseImagesUrl` (checked: the README image becomes `…/raw/HEAD/packages/vscode/images/diagram.png`).

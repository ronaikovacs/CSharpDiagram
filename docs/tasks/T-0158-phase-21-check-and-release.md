---
id: T-0158
type: task
phase: 21-polish
module: none
status: doing
priority: high
depends-on: [T-0150, T-0151, T-0152, T-0154, T-0155, T-0156, T-0157]
---

# T-0158: Check and release phase 21

## Description

The user checks a build of both extensions; with the user's go-ahead both are released under one version.

## Acceptance criteria

- [x] The user has checked the icon and the line ends in both editors.
- [ ] Both Marketplace pages show the new version, the full short description and working links to the GitHub wiki.

## Notes

2026-12-22: the user checked both editors (the Visual Studio icon after a fix, #176) and gave the go-ahead for 1.2.0.

With the release:

- Merge #173 (T-0155, the old `wiki/` files).
- Give the *Unreleased* part of the changelog its version and date.
- Describe the new line-end drag in the GitHub wiki (the pages on working with diagrams and on shortcuts). They describe 1.1.0 until then.

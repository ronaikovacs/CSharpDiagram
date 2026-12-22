---
id: T-0158
type: task
phase: 21-polish
module: none
status: done
priority: high
depends-on: [T-0150, T-0151, T-0152, T-0154, T-0155, T-0156, T-0157]
---

# T-0158: Check and release phase 21

## Description

The user checks a build of both extensions; with the user's go-ahead both are released under one version.

## Acceptance criteria

- [x] The user has checked the icon and the line ends in both editors.
- [x] Both Marketplace pages show the new version, the full short description and working links to the GitHub wiki.

## Notes

2026-12-22: the user checked both editors (the Visual Studio icon after a fix, #176) and gave the go-ahead for 1.2.0.

Released on 2026-12-22 with tag `v1.2.0` ([run 51145863274](https://github.com/ronaikovacs/CSharpDiagram/actions/runs/51145863274)), after a dry run. Merged with it: #173 (T-0155). The GitHub wiki describes the new line-end drag. Both Marketplace pages were checked: version 1.2.0, the full description, every link to the wiki works.

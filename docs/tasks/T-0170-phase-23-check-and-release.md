---
id: T-0170
type: task
phase: 23-qualifier-room-and-wiki
module: none
status: done
priority: high
depends-on: [T-0168, T-0169]
---

# T-0170: Check and release phase 23

## Description

The user checks a build of both extensions; with the user's go-ahead both are released under one version. The new wiki is live already (T-0169).

## Acceptance criteria

- [x] The user has checked the qualifier boxes in an editor (both, 2026-12-26).
- [x] Both Marketplace pages show the new version, with working links into the new wiki.

## Notes

Released on 2026-12-26 with tag `v1.3.1` ([run 51984652861](https://github.com/ronaikovacs/CSharpDiagram/actions/runs/51984652861)), after a dry run. Open VSX skipped, no token (decision of 2026-12-20).

Left for later, seen in the check: at the end of the lines, names and multiplicities can overlap when several lines reach one small box, two lines of a type to itself end at the same spot, and a line can run through a name.

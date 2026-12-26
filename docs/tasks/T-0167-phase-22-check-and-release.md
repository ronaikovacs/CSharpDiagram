---
id: T-0167
type: task
phase: 22-templates-and-qualifiers
module: none
status: done
priority: high
depends-on: [T-0166]
---

# T-0167: Check and release phase 22

## Description

The user checks a build of both extensions; with the user's go-ahead both are released under one version, and the wiki is updated.

2026-12-26: the user checked both editors, all works; asked for one change before the release, several bindings on a line each (#186).

## Acceptance criteria

- [x] The user has checked templates and qualifiers in both editors.
- [x] Several bindings on one line to a generic base type are on a line each, under `«bind»` (the user, 2026-12-26).
- [x] Both Marketplace pages show the new version; the wiki describes it.

## Notes

Released on 2026-12-26 with tag `v1.3.0` ([run 51971201334](https://github.com/ronaikovacs/CSharpDiagram/actions/runs/51971201334)). The GitHub wiki describes templates and qualifiers. Open VSX skipped, no token (decision of 2026-12-20).

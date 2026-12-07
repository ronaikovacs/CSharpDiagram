---
id: T-0057
type: chore
phase: 99-maintenance
module: vscode
status: done
priority: medium
depends-on: []
---

# T-0057: Release workflow: VSIX on GitHub Releases

## Description

A GitHub Actions workflow that builds the VSIX and attaches it to a GitHub release when a version tag is pushed (D-83). See [99-maintenance.md](../plan/99-maintenance.md).

## Acceptance criteria

- [x] A pushed tag `v<version>` runs CI, packages the VSIX and creates a release with it; a tag that does not match the `package.json` version fails.
- [x] A manual run builds the VSIX as a workflow artifact without a release.
- [x] `vsce package` runs without prompts (no repository field or licence yet).

## Notes

- Requested by the user on 2026-12-07 (release option 2).
- D-83: tag-driven, pre-release for versions with `-`; the engine is published with English resources only, which drops Roslyn's 13 satellite folders from the VSIX; engine XML docs left out via `.vscodeignore`.
- The CI workflow got a `workflow_call` trigger so the release reuses it.
- Not run yet: the tag path (creating a real release) — the first `v*` tag is the user's step. The manual run was checked on main after the merge.

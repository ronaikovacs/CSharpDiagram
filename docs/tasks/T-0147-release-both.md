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

- [x] A dry run (no publish) builds both packages from a tag on a fork branch or with publishing disabled.
- [x] No stored token.

## Notes (2026-12-21, night mode)

- `release.yml` builds the Visual Studio VSIX on windows-latest, creates one release with both VSIX files, and publishes stable tags to the Visual Studio Marketplace with `VsixPublisher publish … -oidc`.
- Only a pushed tag releases. A manual run is the dry run, on any ref, and it also checks that VsixPublisher is in the package cache.
- The dry run passed on the branch: [run 50907796650](https://github.com/ronaikovacs/CSharpDiagram/actions/runs/50907796650). Both packages were built; release and publish were skipped.
- CI's own VSIX artifact is renamed `visualstudio-vsix-ci`, so the release's `csd-*` download takes only the versioned files.
- Not verifiable before the first stable tag (T-0149): that the Marketplace's Trusted Publishing policy accepts a first Visual Studio listing from this workflow.

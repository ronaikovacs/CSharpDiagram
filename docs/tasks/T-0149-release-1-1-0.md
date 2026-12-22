---
id: T-0149
type: task
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: done
priority: high
depends-on: [T-0148]
---

# T-0149: Release 1.1.0

## Description

With the user's go-ahead: version 1.1.0, tag, both extensions published, the Visual Studio one installed from the Marketplace.

## Acceptance criteria

- [x] Both Marketplace pages show 1.1.0.
- [x] The user installed the Visual Studio extension from the Marketplace.

## Notes

- 2026-12-22: tag `v1.1.0` pushed. The GitHub release and the VS Code extension were published; the Visual Studio upload failed (VS30063 "not authorized", [run 51072068700](https://github.com/ronaikovacs/CSharpDiagram/actions/runs/51072068700)). Another project saw the same error with the same VsixPublisher, 18.13.1091, and none with 18.12.1606 ([cv4vs-agents#382](https://github.com/Corsinvest/cv4vs-agents/pull/382)). `.github/scripts/publish-visualstudio.ps1` therefore pins 18.12.1606 and exchanges the token itself, and `release.yml` can publish an existing release's Visual Studio VSIX on its own (`publish_visualstudio_tag`).
- 2026-12-22: with 18.12.1606 the upload was authorized but refused (VsixPub0029, [run 51074693685](https://github.com/ronaikovacs/CSharpDiagram/actions/runs/51074693685)): the publisher's display name on the Marketplace and the `Publisher` in the VSIX manifest must be the same. The user changed the display name to `ronaikovacs`, and the 1.1.0 upload succeeded ([run 51095413557](https://github.com/ronaikovacs/CSharpDiagram/actions/runs/51095413557)). The published VSIX is byte for byte the one in the GitHub release.
- Known flaw: the Marketplace cuts the short description at 200 characters ("Free, MIT lice"). It comes from `Description` in `source.extension.vsixmanifest`; shorten it in the next release.
- 2026-12-22: the user installed the Visual Studio extension from the Marketplace; it works.

---
id: T-0145
type: task
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: done
priority: medium
depends-on: [T-0144]
---

# T-0145: Marketplace page and publish manifest

## Description

Marketplace overview, icon, screenshots taken in Visual Studio, licence, third-party notices, privacy note, and the `publishManifest.json` for `VsixPublisher`.

## Acceptance criteria

- [x] `VsixPublisher` accepts the manifest and the VSIX (dry run where possible).
- [x] Screenshots show light and dark themes.

## Notes (2026-12-21, night mode)

- `src/Csd.VisualStudio/Marketplace/`:
  - `overview.md`: the Marketplace page, adapted from the VS Code README for Visual Studio menus, the .NET lookup and Visual Studio 2026. Images are absolute GitHub URLs, because VsixPublisher uploads only the text.
  - `publishManifest.json`: publisher `ronaikovacs`, internal name `csd-visualstudio`, categories modeling and coding, free.
  - `THIRD-PARTY-NOTICES.md`: the engine's packages. The extension ships no others, since Visual Studio provides them.
  - `icon.png`, and the preview `diagram.png`.
- The VSIX manifest now has the licence (the repository's, packed as `Marketplace/LICENSE.txt`), icon, preview image, more-info link and tags. Packaging tests check them.
- Decisions (night mode):
  - **D-216 (parked):** screenshots taken in Visual Studio, light and dark, are not done. Taking them means driving Visual Studio, which needs the user. Until then the page uses the VS Code screenshot: the canvas looks the same apart from the theme colours. Done at T-0148 with the user, or the user takes them; replace `Marketplace/diagram.png` and add a dark one.
  - **D-217:** Q&A is off (`qna: false`); feedback goes to GitHub issues, as the page says.
  - **D-218:** categories `modeling` and `coding`.
- VsixPublisher has no dry run that skips the upload, so "accepts the manifest and the VSIX" is checked at the first publish (T-0149). Its required fields are covered by a test.
- Both criteria stay open: VsixPublisher acceptance and the screenshots.
- After review:
  - The page no longer claims that every command is in the CSD menu.
  - It says the Error List is filled only while the diagram is open, and that files are "never built".
  - The VSIX preview image is now the square icon (the 1300×780 screenshot is only on the overview).
  - Tags are separated by semicolons.
  - A test checks that the notices name every engine library.
- The overview's image and the wiki link resolve only after merge and T-0146; both are on `main` before T-0149.
- 2026-12-22: D-216 is done. `diagram-dark.png` and `diagram-light.png` are taken in Visual Studio (title and status bars cropped off, as they show the account and folders); `diagram.png` is gone.
- 2026-12-22: VsixPublisher accepted the manifest and the VSIX ([run 51095413557](https://github.com/ronaikovacs/CSharpDiagram/actions/runs/51095413557), T-0149).

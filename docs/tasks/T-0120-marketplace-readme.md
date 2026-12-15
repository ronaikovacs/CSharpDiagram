---
id: T-0120
type: task
phase: 18-public-release
module: vscode
status: review
priority: high
depends-on: []
---

# T-0120: Extension README with screenshots

## Description

`packages/vscode/README.md` is the Marketplace page: what CSD does, PNG screenshots, requirements, a short how-to, the commands, privacy, links to the wiki.

## Acceptance criteria

- [x] README in the VSIX; images are PNG; no SVG.
- [x] States that the extension sends no telemetry.

## Notes

- `packages/vscode/README.md`; one screenshot `images/diagram.png` (the canvas with the AbstractFactory model, light theme, rendered headless; no VS Code frame). Wiki links are absolute GitHub URLs: they work once the repository is public (decision 2).
- **D-206** (night decision): one screenshot only for now; a real VS Code screenshot (code view beside the diagram) can replace it at T-0127.
- The image path is relative: `vsce` rewrites it to the repository's raw URL, which also needs a public repository.
- Review: one blocker fixed (where *Add to Diagram*, *Update from Code* and *Add Referenced Type* appear). The image link needed base URLs, fixed in T-0121's packaging step.

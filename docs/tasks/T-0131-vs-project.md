---
id: T-0131
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: todo
priority: high
depends-on: [T-0128]
---

# T-0131: Project, packaging and Windows CI

## Description

`src/Csd.VisualStudio` and `tests/Csd.VisualStudio.Tests` in `Csd.VisualStudio.slnx`, as proven in T-0128. The build puts the published engine and the canvas bundle into the VSIX and takes the version from `packages/vscode/package.json` (ADR 0013).

## Acceptance criteria

- [ ] `dotnet build Csd.VisualStudio.slnx` builds the VSIX with engine and canvas inside; `Csd.slnx` is unchanged.
- [ ] The VSIX version equals `packages/vscode/package.json`.
- [ ] CI has a Windows job that builds and tests it; the existing checks are unchanged.
- [ ] A test in `Csd.VisualStudio.Tests` (Windows; `Csd.ArchitectureTests` runs on Linux) checks that `Csd.VisualStudio` uses only `Csd.Core.Contracts` sources and no project references.
- [ ] Repository build rules hold: warnings as errors, versions only in `Directory.Packages.props`; the two exceptions (no doc file, CA2007) are commented in the project.

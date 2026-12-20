---
id: T-0131
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: review
priority: high
depends-on: [T-0128]
---

# T-0131: Project, packaging and Windows CI

## Description

`src/Csd.VisualStudio` and `tests/Csd.VisualStudio.Tests` in `Csd.VisualStudio.slnx`, as proven in T-0128. The build puts the published engine and the canvas bundle into the VSIX and takes the version from `packages/vscode/package.json` (ADR 0013).

## Acceptance criteria

- [x] `dotnet build Csd.VisualStudio.slnx` builds the VSIX with engine and canvas inside; `Csd.slnx` is unchanged.
- [x] The VSIX version equals `packages/vscode/package.json`.
- [x] CI has a Windows job that builds and tests it; the existing checks are unchanged.
- [x] A test in `Csd.VisualStudio.Tests` (Windows; `Csd.ArchitectureTests` runs on Linux) checks that `Csd.VisualStudio` uses only `Csd.Core.Contracts` sources and no project references.
- [x] Repository build rules hold: warnings as errors, versions only in `Directory.Packages.props`; the two exceptions (no doc file, CA2007) are commented in the project.

## Result

- `Csd.VisualStudio.csproj` publishes the engine in-process (MSBuild task, so no nested `dotnet` reads `global.json`) and adds it and `packages/vscode/dist/webview.js` to the VSIX; the build stops with a clear message if `npm run build` was not run.
- The manifest version comes from `packages/vscode/package.json` through a `GetCsdVersion` target.
- `PackagingTests` (9 tests with the contract round trip) check the built VSIX: version, engine and canvas inside, no StreamJsonRpc / System.Text.Json / WebView2, and that the host uses only the contract sources.
- CI: new Windows job `Visual Studio extension build and test`, which uploads the VSIX.

---
id: T-0128
type: spike
phase: 19-visual-studio-editor
module: visualstudio
status: review
priority: high
depends-on: []
---

# T-0128: Spike: Visual Studio project, contract types and CI build

## Description

Question: how do we build a Visual Studio 2026 extension from this repository, locally and in CI, and how does a .NET Framework 4.8 host get the contract types?

Throwaway code on a `spike/` branch; it is not merged.

## Acceptance criteria

- [x] An empty extension (VSSDK package, `.csd` registered) builds from the command line and loads in Visual Studio 18.13 (18.9 was updated during the spike) (experimental instance).
- [x] The project SDK is chosen: `Microsoft.VisualStudio.Sdk.Build`, or `Microsoft.NET.Sdk` with `Microsoft.VSSDK.BuildTools`.
- [x] The same build passes on a GitHub Windows runner.
- [x] The `Csd.Core.Contracts` sources compile for .NET Framework 4.8 and read and write a fixture correctly, or JSON pass-through is chosen instead.
- [x] `Csd.slnx` still builds on Linux, untouched.
- [x] It is known whether repository settings (`Directory.Build.props`, warnings as errors, central versions) work for the new project.

## Notes

- Visual Studio Community 2026 18.9 with the extension workload is installed on the dev machine.
- The project SDK documentation names Visual Studio 18.11 or later.

## Result

**It works, with plain `dotnet build`, locally and on a GitHub Windows runner** (run 50670437360).

- **Project SDK:** `Microsoft.NET.Sdk` with `Microsoft.VSSDK.BuildTools` and `VSSDKBuildToolsAutoSetup`. It builds without Visual Studio on the machine. `Microsoft.VisualStudio.Sdk.Build` was not needed and not tried.
- **API version:** compiled against `Microsoft.VisualStudio.SDK` 17.14, which Visual Studio 2026 supports. The manifest asks for 18.0 or later (amd64 and arm64).
- **Contract types:** the `Csd.Core.Contracts` sources are compiled into the host; one polyfill (`IsExternalInit`) is needed. They read and write the AbstractFactory model on .NET Framework 4.8 and inside Visual Studio.
- **Numbers:** .NET Framework writes doubles with other last digits (82.55 as 82.549999999999997). Models therefore go to the canvas as the engine's raw JSON.
- **Shared libraries:** Visual Studio supplies `StreamJsonRpc`, `System.Text.Json` and WebView2 and redirects older versions to its own, so none of them goes into the VSIX.
- **Repository settings** work, with two exceptions for this project: no doc file (CS0419 on .NET Framework) and no CA2007 (Visual Studio code returns to the UI thread through `JoinableTaskFactory`).
- **Own solution:** `Csd.VisualStudio.slnx`; `Csd.slnx` is untouched.
- **Reinstalling a VSIX** needs `devenv /updateconfiguration`, or Visual Studio looks for the extension in its old folder.

---
id: T-0128
type: spike
phase: 19-visual-studio-editor
module: visualstudio
status: todo
priority: high
depends-on: []
---

# T-0128: Spike: Visual Studio project, contract types and CI build

## Description

Question: how do we build a Visual Studio 2026 extension from this repository, locally and in CI, and how does a .NET Framework 4.8 host get the contract types?

Throwaway code on a `spike/` branch; it is not merged.

## Acceptance criteria

- [ ] An empty extension (VSSDK package, `.csd` registered) builds from the command line and loads in Visual Studio 18.9 (experimental instance).
- [ ] The project SDK is chosen: `Microsoft.VisualStudio.Sdk.Build`, or `Microsoft.NET.Sdk` with `Microsoft.VSSDK.BuildTools`.
- [ ] The same build passes on a GitHub Windows runner.
- [ ] The `Csd.Core.Contracts` sources compile for .NET Framework 4.8 and read and write a fixture correctly, or JSON pass-through is chosen instead.
- [ ] `Csd.slnx` still builds on Linux, untouched.
- [ ] It is known whether repository settings (`Directory.Build.props`, warnings as errors, central versions) work for the new project.

## Notes

- Visual Studio Community 2026 18.9 with the extension workload is installed on the dev machine.
- The project SDK documentation names Visual Studio 18.11 or later.

## Result

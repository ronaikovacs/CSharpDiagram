---
id: T-0130
type: spike
phase: 19-visual-studio-editor
module: visualstudio
status: todo
priority: high
depends-on: [T-0128]
---

# T-0130: Spike: find .NET 10 and run the engine from Visual Studio

## Description

Question: can the extension find .NET 10 as in ADR 0012, start the engine and render a fixture without blocking Visual Studio?

Throwaway code on a `spike/` branch; it is not merged.

## Acceptance criteria

- [ ] The engine starts with an installed runtime.
- [ ] The engine starts with only the copy inside Visual Studio 2026.
- [ ] With neither, the host sees a clear failure it can turn into the download message.
- [ ] `diagram/render` and `diagram/edit` of the AbstractFactory fixture work over stdio from .NET Framework 4.8; the StreamJsonRpc version is chosen.
- [ ] Engine error codes (-32010 to -32012) arrive unchanged in the host.
- [ ] The engine process ends when Visual Studio closes or crashes.
- [ ] Times for start and first render are recorded.

## Notes

- Visual Studio 18.9 contains the .NET 10.0.11 runtime under `dotnet\net10.0\runtime`.

## Result

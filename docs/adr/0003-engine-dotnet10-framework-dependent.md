# ADR 0003: Engine on .NET 10, framework-dependent

- **Status:** Accepted
- **Date:** 2026-12-05

## Context

The engine ships inside the VS Code extension and must run on Windows, macOS and Linux. The design docs first named .NET 8.

## Options

1. **.NET 10, framework-dependent.** One platform-neutral VSIX; the runtime is acquired via Microsoft's .NET Install Tool extension (`ms-dotnettools.vscode-dotnet-runtime`).
2. **.NET 10, self-contained.** No runtime needed, but one VSIX per platform (~70 MB each).
3. **.NET 8.** Older LTS, support ends November 2026.

## Decision

Option 1. `Csd.Core` and `Csd.Engine` target `net10.0` (current LTS; SDK pinned in `global.json`). The extension declares a dependency on the .NET Install Tool and asks it for a .NET 10 runtime before starting the engine. `Csd.Core` targets `net10.0`, not `netstandard2.0`, because Visual Studio will also start the separate engine process instead of loading `Csd.Core` in-process.

## Consequences

- Small VSIX, one package for all platforms.
- **First start may download the runtime.** In spike T-0006 that took about 9 s. The host:
  - calls `dotnet.findPath` first, so an installed .NET 10+ is used without a download
  - calls `dotnet.acquire` otherwise, with progress
  - treats an `undefined` result as a failure (the Install Tool shows its own error notification) and shows one *Retry* message of its own
- **Packaging:** the engine is published with `-p:UseAppHost=false` into the VSIX, without `.pdb` files, with `InvariantGlobalization` (the engine formats no culture-specific text). That is 13 MB, 4.8 MB zipped (T-0006).
- Visual Studio extension: the engine process runs outside Visual Studio's .NET Framework 4.8 process, which also avoids Roslyn version conflicts.
- Amendment 2026-12-21: the engine sets `RollForward=Major`, so in both hosts it also runs on .NET 11 and later runtimes.

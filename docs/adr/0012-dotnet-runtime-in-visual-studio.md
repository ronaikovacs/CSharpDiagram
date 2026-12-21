# ADR 0012: Finding .NET 10 in Visual Studio

- **Status:** Accepted (user decision, 2026-12-20); the use of Visual Studio's own copy is subject to spike T-0130
- **Date:** 2026-12-20

## Context

The engine needs a .NET 10 runtime (ADR 0003). In VS Code the .NET Install Tool finds or downloads it. Visual Studio has no such tool.

## Options

1. **Find it, else link to the download.** Small package.
2. **Ship .NET inside** (self-contained engine). Nothing to install, but a much larger package and separate x64 and Arm64 engines.

## Decision

Option 1, in this order:

1. An installed .NET 10 or later runtime (`DOTNET_ROOT`, then the default install folder).
2. The copy inside Visual Studio 2026 (`<install>\dotnet\net10.0\runtime`; 10.0.11 found in 18.9). It is undocumented, so it is only a fallback.
3. Otherwise a message with a *Download .NET 10* link and *Retry*.

## Consequences

- Most Visual Studio 2026 users should need no extra install; T-0130 checks this.
- If a later Visual Studio moves its copy, step 3 still gives the user a way forward.
- The host never downloads anything itself, so the privacy statement stays simple.
- The engine rolls forward to newer major runtimes (`RollForward=Major`, 2026-12-21), so Visual Studio's own copy (step 2) is also used when it is .NET 11 or later.

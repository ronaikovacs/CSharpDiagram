---
id: T-0132
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: review
priority: high
depends-on: [T-0131]
---

# T-0132: Engine client, .NET lookup and the CSD output pane

## Description

C# `EngineClient` (start on first use, `initialize`, restart limit as D-55, shutdown) and `RuntimeLocator` (ADR 0012: installed .NET 10, then Visual Studio's copy, else a message with *Download .NET 10* and *Retry*). Engine log and host events go to a *CSD* pane in the Output window.

## Acceptance criteria

- [x] Unit tests run the real engine from .NET Framework: render, edit, error codes, restart limit, shutdown.
- [x] `RuntimeLocator` is tested with fake folders for all three cases.
- [ ] The engine log appears in the *CSD* output pane. (Code in place; checked in Visual Studio with T-0134, since nothing loads the package before the editor exists.)
- [ ] Moved to T-0134 (it needs the editor window): with no runtime found, the editor shows *Download .NET 10* (opens the download page) and *Retry*; tested with a fake locator.
- [x] No download, no network use.

## Result

- `Engine/RuntimeLocator`: ADR 0012 order (`DOTNET_ROOT`, `%ProgramFiles%\dotnet`, then the newest `<VS>\dotnet\net<N>.0\runtime` with N ≥ 10); a runtime counts only if `shared\Microsoft.NETCore.App` has a version ≥ 10.
- `Engine/EngineClient` (Facade, port of `engineClient.ts`): starts on first request in the engine folder, `initialize` as `visualstudio`, restart limit D-55 (also counting a `dotnet.exe` that does not start), `Reset`, engine errors as `EngineCallException` with their code. Dispose closes the pipes and kills the engine after 2 s if needed. No `SemaphoreSlim` and no blocking waits (Visual Studio threading analyzers).
- `OutputPane` and `CsdPackage`: the *CSD* Output pane and one engine for the package, found with `RuntimeLocator`.
- Tests: 5 locator cases on fake folders; 7 engine client cases against the real engine packed into the VSIX (render and edit of AbstractFactory, -32012, no runtime, missing dotnet and the restart limit, an engine that ends during start, restart after a kill, dispose).

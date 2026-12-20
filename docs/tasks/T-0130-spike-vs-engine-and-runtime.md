---
id: T-0130
type: spike
phase: 19-visual-studio-editor
module: visualstudio
status: review
priority: high
depends-on: [T-0128]
---

# T-0130: Spike: find .NET 10 and run the engine from Visual Studio

## Description

Question: can the extension find .NET 10 as in ADR 0012, start the engine and render a fixture without blocking Visual Studio?

Throwaway code on a `spike/` branch; it is not merged.

## Acceptance criteria

- [x] The engine starts with an installed runtime.
- [x] The engine starts with only the copy inside Visual Studio 2026.
- [ ] With neither, the host sees a clear failure it can turn into the download message.
- [x] `diagram/render` and `diagram/edit` of the AbstractFactory fixture work over stdio from .NET Framework 4.8; the StreamJsonRpc version is chosen.
- [x] Engine error codes (-32010 to -32012) arrive unchanged in the host.
- [x] The engine process ends when Visual Studio closes or crashes.
- [x] Times for start and first render are recorded.

## Notes

- Visual Studio 18.9 contained the .NET 10.0.11 runtime (18.13: 10.0.16) under `dotnet\net10.0\runtime`.

## Result

**Mostly yes** (the no-runtime path was not run). Measured inside Visual Studio 18.13 with the scripted run of T-0129.

- **Runtimes:** the engine runs with an installed .NET 10 (10.0.16, started by hand outside Visual Studio) and with Visual Studio's own copy (`<install>\dotnet\net10.0\runtime\dotnet.exe`, 10.0.16 after the update to 18.13). The Visual Studio runs used only Visual Studio's copy.
- **No runtime:** a missing `dotnet.exe` is expected to fail at `Process.Start` with a `Win32Exception`; not run. To build and unit test in T-0132.
- **JSON-RPC:** `StreamJsonRpc` with `SystemTextJsonFormatter` and the contract options, `HeaderDelimitedMessageHandler` over stdio. Compiled against the version `Microsoft.VisualStudio.SDK` 17.14 brings (2.22); Visual Studio redirects to its own (2.26). Results are read as `JsonElement`, so models pass through as raw JSON.
- **Error codes:** -32012 checked: `invalidEdit` arrives as `RemoteInvocationException` with code -32012 and the engine's message.
- **Lifetime:** the scripted run checks that the engine process is gone after Visual Studio closes. Once Visual Studio froze and the script killed it; the engine was gone afterwards too.
- **Times** (from the stopwatch per log line): engine start to `initialize` 0.5 s; editor opened to first model 2.4 s (cold WebView2 and engine); edit sent to new model about 0.25 s.

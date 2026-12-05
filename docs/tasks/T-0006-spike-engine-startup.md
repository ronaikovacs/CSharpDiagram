---
id: T-0006
type: spike
phase: 01-planning
module: none
status: done
priority: high
depends-on: [T-0007]
---

# T-0006: Runtime acquisition, engine start and JSON-RPC round trip

## Description

Prototype the host ↔ engine connection: acquire a .NET 10 runtime via `ms-dotnettools.vscode-dotnet-runtime` (`dotnet.acquire`), start `Csd.Engine.dll` with it, connect `vscode-jsonrpc` ↔ `StreamJsonRpc` with LSP-style framing over stdio, round-trip `initialize`, cancel a request, restart after a crash. Measure first-start time.

## Acceptance criteria

- [x] Prototype extension + engine stub doing the round trip.
- [x] Result section: API calls, packaging of `Csd.Engine` inside the VSIX, timings, error handling for failed acquisition.
- [x] ADR 0003 / 0004 updated if needed.

## Notes

## Result

Done on 2026-12-05, on VS Code 1.149.0, Windows 11 x64, the .NET Install Tool 3.2.0, StreamJsonRpc (latest) and vscode-jsonrpc 8.2. Code is on branch `spike/T-0006-engine-startup` (`spikes/T-0006`, never merged):

- `engine/` is an engine stub named `Csd.Engine`.
- `ext/` is a test extension that runs the whole sequence on activation.
- The log of the second, fixed run is kept as `engine-log.evidence.jsonl`.

All steps work end to end.

### Runtime

| Call | Result | Time |
|---|---|---|
| `dotnet.findPath` (`version: "10.0"`, `mode: "runtime"`, `versionSpecRequirement: "greater_than_or_equal"`, `rejectPreviews: true`) | the installed `C:\Program Files\dotnet\dotnet.exe` | 54–211 ms |
| `dotnet.acquire` (`version: "10.0"`, `mode: "runtime"`), first time | **downloaded** 10.0.15 into the Install Tool's global storage | **8.7 s** |
| `dotnet.acquire`, already acquired | path from the cache | 78–250 ms |
| `dotnet.acquire` with an invalid version (`"99.0"`) | **does not throw**: resolves to `undefined` and shows its own error notification with *Report an issue* / *More information* | 0.3–0.5 s |

**Strategy for phase 08 (`RuntimeLocator`):**

1. Call `dotnet.findPath` first, so an installed .NET 10+ is used without a download.
2. Otherwise call `dotnet.acquire` inside `vscode.window.withProgress`, since the first download takes about 9 s.
3. Treat an `undefined` result (or an exception) as a failure. The Install Tool has already shown its own error, so we show one message of our own, "CSD needs the .NET 10 runtime", with a *Retry* action. Each open diagram shows an error state instead of a canvas.

### Engine process and JSON-RPC

**Start:** `spawn(dotnetPath, [<extension>/engine/Csd.Engine.dll])`, with stdio as pipes.

- The engine was listening about 64–106 ms after process start.
- **`initialize` answered 260–360 ms after spawn.**

**Calls (Roslyn = parsing `AbstractFactory.csd`):**

| Step | Time |
|---|---|
| First Roslyn parse | 243 ms in the engine, 308 ms end to end (Roslyn load + JIT) |
| Warm parse | 4 ms, 11 ms end to end |
| Round trip of a small request | 0.3 ms on average when warm; the first calls of a new method up to about 47 ms (JIT) |

**Expected first diagram:** about 0.6 s when .NET is installed, plus about 9 s once if it must be downloaded. To hide part of it, the host can send `initialize` while the canvas loads, and the engine can warm Roslyn in the background after `initialize`.

**Behaviour:**

- **Cancellation:** `$/cancelRequest` (via a `CancellationToken` in vscode-jsonrpc) reaches the `CancellationToken` parameter of the .NET method. The request fails with **-32800** after about 210 ms (cancel sent at 200 ms).
- **Unknown method:** fails with -32601.
- **Crash (exit code 3):**
  - The process `exit` event fired, and the connection closed.
  - **Pending requests were not rejected** when the stream ended. They hung until the host called `connection.dispose()`, then failed with -32097. The host must dispose the connection on process exit.
  - The restart answered `initialize` 360 ms after spawn, and parsing worked.
- **Orderly stop:** `shutdown` (request) and `exit` (notification) ended the process with code 0 in about 20 ms.

**Required engine code (phase 06):**

```csharp
var formatter = new SystemTextJsonFormatter { JsonSerializerOptions = /* a copy of ContractJson.Options (T-0004) */ };
var handler = new HeaderDelimitedMessageHandler(Console.OpenStandardOutput(), Console.OpenStandardInput(), formatter);   // LSP framing
using var rpc = new JsonRpc(handler);
rpc.AddLocalRpcTarget(server, new JsonRpcTargetOptions { MethodNameTransform = CommonMethodNameTransforms.CamelCase, UseSingleObjectParameterDeserialization = true });
rpc.StartListening();
```

- Method names containing `/` (`diagram/render`) need `[JsonRpcMethod("diagram/render", UseSingleObjectParameterDeserialization = true)]`.
- With `AddLocalRpcMethod`, the single-object parameter is not deserialized: the spike's first run failed with -32602.
- Logs go to stderr only. stdout belongs to the protocol.

**Required host code (phase 08):** `createMessageConnection(new StreamMessageReader(proc.stdout), new StreamMessageWriter(proc.stdin))` from `vscode-jsonrpc/node`, then:

- On process `exit`: dispose the connection, log it, restart on the next request, and re-render the open diagrams.
- Cancel an older `diagram/render` with a `CancellationTokenSource` when a newer one starts.

### Packaging inside the VSIX

- **Publish command:** `dotnet publish src/Csd.Engine -c Release -p:UseAppHost=false`. Without `UseAppHost=false`, a Windows-only `Csd.Engine.exe` is added, and it is not needed since we start the engine with `dotnet`.
- **What goes in:** the publish output is copied to `packages/vscode/engine/`, without `.pdb` files.
- **Size:** 15 files, **13.2 MB uncompressed, 4.8 MB zipped.** Roslyn is 9.8 MB of that. StreamJsonRpc brings in Newtonsoft.Json, MessagePack, Nerdbank.Streams and VS Threading (about 2.5 MB together).
- **One VSIX for all platforms** (ADR 0003 confirmed): there is no RID-specific code.
- **Settings in the spike:** `InvariantGlobalization` and `SatelliteResourceLanguages=en` keep the output small. The engine does no culture-specific formatting, so `InvariantGlobalization` is safe.
- ReadyToRun would cut the cold Roslyn time but needs one VSIX per platform. It is not planned for v1; we can measure it again if the first render feels slow.

### Not tested

- macOS and Linux.
- A machine without any .NET installed (findPath → acquire was tested, but with .NET present globally).
- Offline acquisition failure. Only the invalid-version error path was tested; the Install Tool shows its error for network failures the same way.
- The VSIX build itself (phase 08).

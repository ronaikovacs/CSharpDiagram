---
id: T-0042
type: task
phase: 08-module-vscode
module: vscode
status: todo
priority: high
depends-on: []
---

# T-0042: Engine publish, `RuntimeLocator`, `EngineClient`

## Description

Publish the engine into `packages/vscode/engine/` (`npm run build:engine`, D-60). `RuntimeLocator` per spike T-0006: `dotnet.findPath` (≥ 10.0, no previews), else `dotnet.acquire` inside `withProgress`; `undefined` or an exception → one "CSD needs the .NET 10 runtime" message with *Retry*. `EngineClient` (no `vscode` import, D-53): starts `dotnet Csd.Engine.dll` on first use, `initialize` with `ProtocolVersion.current`, `render` / `edit` with cancellation, forwards stderr lines to `log`, disposes the connection when the process exits and starts a new one on the next request (D-55: more than 3 exits in 60 s → `EngineUnavailableError`). `dispose` sends `shutdown` + `exit`, kills after 2 s.

## Acceptance criteria

- [ ] `npm run build:engine` publishes Release output without `.pdb` into `packages/vscode/engine/` (git-ignored).
- [ ] Vitest against the real engine: `render` of `AbstractFactory.csd` equals the golden model; an edit returns text edits; `invalidEdit` arrives as a `ResponseError` with -32012.
- [ ] Killing the process: the next `render` succeeds on a new process; 4 exits within 60 s give `EngineUnavailableError`.
- [ ] `dispose` ends the process with exit code 0.
- [ ] `RuntimeLocator` logic tested with a fake command runner (findPath hit, acquire, failure + Retry).

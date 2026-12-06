---
id: T-0042
type: task
phase: 08-module-vscode
module: vscode
status: review
priority: high
depends-on: []
---

# T-0042: Engine publish, `RuntimeLocator`, `EngineClient`

## Description

Publish the engine into `packages/vscode/engine/` (`npm run build:engine`, D-60). `RuntimeLocator` per spike T-0006: `dotnet.findPath` (≥ 10.0, no previews), else `dotnet.acquire` inside `withProgress`; `undefined` or an exception → one "CSD needs the .NET 10 runtime" message with *Retry*. `EngineClient` (no `vscode` import, D-53): starts `dotnet Csd.Engine.dll` on first use, `initialize` with `ProtocolVersion.current`, `render` / `edit` with cancellation, forwards stderr lines to `log`, disposes the connection when the process exits and starts a new one on the next request (D-55: more than 3 exits in 60 s → `EngineUnavailableError`). `dispose` sends `shutdown` + `exit`, kills after 2 s.

## Acceptance criteria

- [x] `npm run build:engine` publishes Release output without `.pdb` into `packages/vscode/engine/` (git-ignored).
- [x] Vitest against the real engine: `render` of `AbstractFactory.csd` equals the golden model; an edit returns text edits; `invalidEdit` arrives as a `ResponseError` with -32012.
- [x] Killing the process: the next `render` succeeds on a new process; 4 exits within 60 s give `EngineUnavailableError`.
- [x] `dispose` ends the process with exit code 0.
- [x] `RuntimeLocator` logic tested with a fake command runner (findPath hit, acquire, failure + Retry).

## Notes

- Review: a `dotnet` that fails to start counts as an exit (D-55); the Retry message is not awaited, `RuntimeLocator.onRetry` tells the sessions to render again. The *Restart Engine* message (D-55) and the runtime error state are wired in T-0044.

- `src/engineClient.ts`, `src/runtime.ts` (ports instead of a `vscode` import), tests in `test/engineClient.test.ts` and `test/runtime.test.ts` (real engine, published on demand by `test/engine.ts`).
- CI: the TypeScript job now sets up .NET, since the extension's tests run the engine.
- `EngineClient.reset()` clears the exit history for the *Restart Engine* action (D-55).

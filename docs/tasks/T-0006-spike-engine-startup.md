---
id: T-0006
type: spike
phase: 01-planning
module: none
status: doing
priority: high
depends-on: [T-0007]
---

# T-0006: Runtime acquisition, engine start and JSON-RPC round trip

## Description

Prototype the host ↔ engine connection: acquire a .NET 10 runtime via `ms-dotnettools.vscode-dotnet-runtime` (`dotnet.acquire`), start `Csd.Engine.dll` with it, connect `vscode-jsonrpc` ↔ `StreamJsonRpc` with LSP-style framing over stdio, round-trip `initialize`, cancel a request, restart after a crash. Measure first-start time.

## Acceptance criteria

- [ ] Prototype extension + engine stub doing the round trip.
- [ ] Result section: API calls, packaging of `Csd.Engine` inside the VSIX, timings, error handling for failed acquisition.
- [ ] ADR 0003 / 0004 updated if needed.

## Notes

## Result

*Filled in when the task is done (spikes: findings, chosen option, links to ADR changes).*

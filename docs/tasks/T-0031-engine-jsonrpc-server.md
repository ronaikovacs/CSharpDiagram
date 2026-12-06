---
id: T-0031
type: task
phase: 06-module-engine-host
module: service
status: review
priority: high
depends-on: [T-0030]
---

# T-0031: `Csd.Engine` JSON-RPC server, logging, publish settings

## Description

`EngineServer` and `Program` per the phase 06 contract (StreamJsonRpc, stderr logging, `shutdown`/`exit`, D-43, D-45). Package versions in `Directory.Packages.props`.

## Acceptance criteria

- [x] `Csd.Engine` references only Service and Contracts (architecture test).
- [x] Service errors map to JSON-RPC errors with the 9.2 codes.
- [x] Logs go to stderr only; stdout carries only JSON-RPC.

## Notes

## Result
`EngineServer` + `Program` in `src/Csd.Engine`; StreamJsonRpc 2.26.150 and Microsoft.Extensions.Logging.Console 10.0.15 in `Directory.Packages.props`; `UseAppHost=false`, `InvariantGlobalization=true`.
Review fixes: params are read by EngineServer itself (-32602, or -32003 for a bad edit); EngineRpc maps unexpected exceptions to -32603 (logged, no internals) and post-shutdown failures to -32600; Release builds without .pdb (ADR 0003); coordinates beyond ±1,000,000 are invalidEdit.

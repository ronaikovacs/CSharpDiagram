---
id: T-0031
type: task
phase: 06-module-engine-host
module: service
status: doing
priority: high
depends-on: [T-0030]
---

# T-0031: `Csd.Engine` JSON-RPC server, logging, publish settings

## Description

`EngineServer` and `Program` per the phase 06 contract (StreamJsonRpc, stderr logging, `shutdown`/`exit`, D-43, D-45). Package versions in `Directory.Packages.props`.

## Acceptance criteria

- [ ] `Csd.Engine` references only Service and Contracts (architecture test).
- [ ] Service errors map to JSON-RPC errors with the 9.2 codes.
- [ ] Logs go to stderr only; stdout carries only JSON-RPC.

## Notes

## Result

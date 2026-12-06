---
id: T-0032
type: task
phase: 06-module-engine-host
module: service
status: review
priority: high
depends-on: [T-0031]
---

# T-0032: Integration tests: process, initialize/render/edit, errors, cancellation

## Description

A test project starts `Csd.Engine` as a process and talks JSON-RPC to it over stdio.

## Acceptance criteria

- [x] `initialize`, `diagram/render` (AbstractFactory, equal to the golden engine model) and `diagram/edit` (a golden edit) succeed.
- [x] Protocol mismatch, unreadable text, invalid edit and cancellation give -32001, -32002, -32003 and -32800.
- [x] `shutdown` + `exit` end the process with exit code 0.

## Notes

## Result
`tests/Csd.Engine.Tests` starts `dotnet Csd.Engine.dll` and covers initialize, render (equals the golden engine model), edit (golden `moveBox`), the 9.2 errors, cancellation, shutdown/exit codes, stderr-only logs.
Note: StreamJsonRpc reserves -32003 (ResponseSerializationFailure), so a .NET client sees `invalidEdit` as `RemoteSerializationException` (P-02). Cancellation is checked from the client side (the request is cancelled and the engine keeps working); the -32800 code itself was measured in spike T-0006.

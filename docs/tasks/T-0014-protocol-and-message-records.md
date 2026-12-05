---
id: T-0014
type: task
phase: 02-module-contracts
module: Contracts
status: doing
priority: high
depends-on: [T-0012, T-0013]
---

# T-0014: JSON-RPC, message, metrics and error types

## Description

Complete the contract:

- 6.2: `InitializeParams`, `InitializeResult`, `RenderParams`, `EditParams`, `EditSettings`, `TypeLevelEdgeForm`, `EditResult`, `ExportParams`, `ExportFormat` (`svg`), `ExportResult`.
- 7.1 / 7.2: `HostMessage` and `CanvasMessage` unions (discriminator `type`) with their cases, and the enums `RejectReason` and `ThemeKind`.
- 8: `TextMetrics` with `TextMetrics.Default`.
- 9.2: `ErrorCodes`.

Regenerate the TypeScript types. Then check the whole module against the phase 02 acceptance criteria.

## Acceptance criteria

- [ ] Every type of diagram-contract 3–9 exists in C# and in `@csd/contract` (a test lists the expected type names and compares them with the generated file).
- [ ] Round-trip tests for each message case and each params/result type; `TextMetrics.Default` has the values of section 8.
- [ ] `ErrorCodes` and `ProtocolVersion` are usable from TypeScript as constants.
- [ ] Generated file up to date; `dotnet build`, `dotnet test`, `npm run typecheck`, `npm run build`, `npm test` pass.
- [ ] Phase doc *Contract* section matches the code; diagram-contract.md updated where the implementation clarified it.

## Notes

## Result

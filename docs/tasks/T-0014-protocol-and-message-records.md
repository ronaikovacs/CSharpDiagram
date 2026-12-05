---
id: T-0014
type: task
phase: 02-module-contracts
module: Contracts
status: review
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

- [x] Every type of diagram-contract 3–9 exists in C# and in `@csd/contract` (a test lists the expected type names and compares them with the generated file).
- [x] Round-trip tests for each message case and each params/result type; `TextMetrics.Default` has the values of section 8.
- [x] `ErrorCodes` and `ProtocolVersion` are usable from TypeScript as constants.
- [x] Generated file up to date; `dotnet build`, `dotnet test`, `npm run typecheck`, `npm run build`, `npm test` pass.
- [x] Phase doc *Contract* section matches the code; diagram-contract.md updated where the implementation clarified it.

## Notes

- **`TextMetrics.Default`** exists in C# only. The generator writes no static members of records, and the canvas measures its own metrics. The module contract table says so.
- **Review** by a separate reviewer agent, 2026-12-06. It covered this task and the whole module for phase exit. It found no code defects. It flagged that the spec had not been updated with what the implementation clarified (a task criterion). Fixed in diagram-contract.md:
  - **§3:** which numbers are integers (`line`, `character`, `documentVersion`, `routed`, `route`); discriminators may appear anywhere in an object.
  - **§2.3:** a stale edit gets `editRejected` with reason `stale`, then the current model.
  - **§6.2:** `client` is informational; any string is accepted.
  - **§9.1:** the engine also rejects a missing `kind`, property names in another case and numbers sent as strings. Enum values are matched case-insensitively (the one leniency; senders use camelCase).
- **Also fixed after the review:**
  - The module contract's *Errors* paragraph and the `ContractJson` remarks now list the lenient cases and the `NotSupportedException`.
  - Message tests for an unknown `type`, a missing or miscased `type`, an unknown property, and `type` coming last.
  - Two doc comments now say only what the spec says.

## Result

Done on 2026-12-06 (status `review` until merged).

- **C# types:**
  - 6.2: `InitializeParams`, `InitializeResult`, `RenderParams`, `EditParams`, `EditSettings`, `TypeLevelEdgeForm`, `EditResult`, `ExportParams`, `ExportFormat`, `ExportResult`.
  - 7: `HostMessage` with `ModelMessage`, `EditRejectedMessage`, `SelectMessage`, `ThemeMessage`; `CanvasMessage` with `ReadyMessage`, `MetricsChangedMessage`, `EditMessage`, `OpenAsCodeMessage`, `ExportMessage`; `RejectReason`, `ThemeKind`.
  - 8 and 9.2: `TextMetrics` with `Default`; `ErrorCodes`.
- **C# tests:**
  - `Contracts/ProtocolTests`: request and result shapes, every message case (checked with reflection), negative cases, defaults, error codes, and `svg` as the only export format.
  - `Contracts/SpecCoverageTests`: every type of diagram-contract 3–9 exists in C# and is exported from `generated.ts`, compared as exact sets.
- **TypeScript test:** `packages/contract/test/protocol.test.ts` has exhaustive handlers for host and canvas messages, and checks `ErrorCodes`, `ProtocolVersion` and the optional `grid`.
- **Results:** `generated.ts` regenerated. `dotnet test`: 138 core and 18 architecture tests pass. `npm run typecheck`, `build` and `test` pass.

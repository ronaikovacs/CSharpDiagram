---
id: T-0011
type: task
phase: 02-module-contracts
module: Contracts
status: doing
priority: high
depends-on: []
---

# T-0011: Serializer options, common types and the TypeScript generator

## Description

Build the foundation of the Contracts module so that later tasks only add records and regenerate:

- `ContractJson.Options` as in ADR 0007.
- The common types of diagram-contract 3.1: `Point`, `Rect`, `Side`, `Position`, `Range`, `TextEdit`.
- `tools/Csd.ContractGen`: the reflection generator from spike T-0004, rewritten to the record conventions in [02-module-contracts.md](../plan/02-module-contracts.md#contract) (C# name = TypeScript name, enums → camelCase unions, `[JsonPolymorphic]` → discriminated unions, nullable → optional, `IReadOnlyList<T>` → `T[]`, XML docs → JSDoc, static classes with constants → `as const` objects). It fails loudly on shapes it cannot map, and on a nullable constructor parameter without `= null`.
- `npm run generate:contract` (root); `packages/contract/src/generated.ts` committed with a "generated, do not edit" header; `index.ts` re-exports it (the hand-written `protocolVersion` constant is replaced by the generated `ProtocolVersion`, and its users are updated).
- Drift test `tests/Csd.Core.Tests/Contracts/GeneratedTypeScriptTests`: generates in memory and compares with the committed file; the failure message names the command.
- Architecture test: `Csd.ContractGen` references only `Csd.Core.Contracts` of `Csd.Core`.

## Acceptance criteria

- [ ] `ContractJson.Options` round-trips the 3.1 types; JSON is camelCase, null optionals are omitted, `Side` is written as `"top"` etc.
- [ ] Reading rejects an unknown property, a missing required property, `null` for a non-nullable property and an integer enum value (one test each).
- [ ] Generator unit tests cover each mapping rule and each loud failure (dictionary, generic type, nullable parameter without default).
- [ ] `npm run generate:contract` produces `generated.ts`; running it again gives no diff; the drift test fails when the file is edited by hand.
- [ ] `ProtocolVersion`, `FormatVersion` and the 3.1 types are exported from `@csd/contract`; `npm run typecheck`, `npm run build`, `npm test` pass.
- [ ] The architecture test for `Csd.ContractGen` passes; `tools/Csd.ContractGen` is in `Csd.slnx`.

## Notes

## Result

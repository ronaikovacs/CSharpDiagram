---
id: T-0011
type: task
phase: 02-module-contracts
module: Contracts
status: review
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

- [x] `ContractJson.Options` round-trips the 3.1 types; JSON is camelCase, null optionals are omitted, `Side` is written as `"top"` etc.
- [x] Reading rejects an unknown property, a missing required property, `null` for a non-nullable property and an integer enum value (one test each).
- [x] Generator unit tests cover each mapping rule and each loud failure (dictionary, generic type, nullable parameter without default).
- [x] `npm run generate:contract` produces `generated.ts`; running it again gives no diff; the drift test fails when the file is edited by hand.
- [x] `ProtocolVersion`, `FormatVersion` and the 3.1 types are exported from `@csd/contract`; `npm run typecheck`, `npm run build`, `npm test` pass.
- [x] The architecture test for `Csd.ContractGen` passes; `tools/Csd.ContractGen` is in `Csd.slnx`.

## Notes

- Review by a separate reviewer agent, 2026-12-05: nothing blocking. Fixed:
  - `ContractJson.Options`: `PropertyNameCaseInsensitive = false` and `NumberHandling = Strict`. The web defaults had accepted `{"X":1}` and `{"x":"1"}`, which broke the engine-strict rule (diagram-contract 9.1). ADR 0007 updated.
  - Generator, loud failures added for nullable list elements, nested types, and a union case missing from `[JsonDerivedType]` (it would have vanished silently).
  - Generator, unused paths removed: `[JsonIgnore]` / `[JsonPropertyName]` support (not in the conventions).
  - Generator, output fixes: doc text unescaped (`&lt;` → `<`), method and generic crefs shortened, string constants escaped with relaxed JSON escaping, discriminator value escaped.
  - Test cases added for the shapes T-0012..T-0014 need: optional list, optional enum, `type` discriminator, doc markup, double and string constants.
- Kept on purpose: union cases are written in the order of their `[JsonDerivedType]` attributes (source order, matching the spec); the drift test catches any change. Enum names are still read case-insensitively (System.Text.Json), as accepted in T-0004.
- `Range`/`Position` alias: tests outside the namespace use `using Range = Csd.Core.Contracts.Range;`.

## Result

Done on 2026-12-05 (status `review` until merged).

- `src/Csd.Core/Contracts`: `ContractJson`, `Point`, `Rect`, `Side`, `Position`, `Range`, `TextEdit` (one file each).
- `tools/Csd.ContractGen`: `TypeScriptGenerator` (internal, tested via `InternalsVisibleTo`) and `Program`; in `Csd.slnx` under `/tools/`.
- `npm run generate:contract` writes `packages/contract/src/generated.ts`; `index.ts` only re-exports it. Canvas and extension use `ProtocolVersion.current`.
- Tests: `Contracts/ContractJsonTests` (round trips and rejections), `ContractGen/TypeScriptGeneratorTests` (each mapping rule and each loud failure), `Contracts/GeneratedTypeScriptTests` (drift; checked that a hand edit fails with the command in the message), architecture test `ContractGeneratorUsesOnlyContracts`, Vitest `packages/contract/test/contract.test.ts`.
- `dotnet test`: 43 + 18 pass; `npm run typecheck`, `build`, `test` pass.

# ADR 0007: Contract types generated from C#

- **Status:** Accepted
- **Date:** 2026-12-05

## Context

The diagram model, canvas edits and messages exist on both sides (C# records in `Csd.Core.Contracts`, TypeScript types in `@csd/contract`). Hand-maintained copies drift.

## Options

1. **C# records are the source; TypeScript types are generated** by a tool run in the build.
2. **JSON Schema is the source;** both sides generated.
3. **Both hand-written,** checked by shared fixtures only.

## Decision

Option 1. The C# records are the single definition.

**Generator (spike T-0004):** our own small reflection-based generator, `tools/Csd.ContractGen`, run with `npm run generate:contract`. It writes `packages/contract/src/generated.ts`:

- records become interfaces
- enums become camelCase string-literal unions
- `[JsonPolymorphic]` hierarchies become discriminated unions
- nullable properties become optional properties
- XML docs become JSDoc

We rejected NJsonSchema and TypeGen because they do not produce discriminated unions or omitted optionals without custom templates.

Generated files are committed and marked as generated. A test in `Csd.Core.Tests` regenerates the file in memory and fails on any difference, so `dotnet test` (and CI) catches drift.

Serializer options are fixed in `ContractJson.Options`:

- web defaults (camelCase), but property names case-sensitive and numbers never read from strings (added in T-0011, engine strict per diagram-contract 9.1)
- null omitted on write
- camelCase string enums, integers not allowed
- out-of-order discriminators allowed
- nullable annotations and required constructor parameters respected
- unmapped members disallowed

## Consequences

- One place to change the contract.
- The C# records must be shaped for clean TypeScript:
  - sealed positional records
  - optional values as trailing `T? X = null` parameters (checked by the generator)
  - unions as an abstract record with `[JsonPolymorphic]` / `[JsonDerivedType]` and the TypeScript name as the C# name (e.g. `MoveBoxEdit`)
  - string-literal unions as enums
- The generator only maps the shapes the contract uses. New shapes (dictionaries, generics) need a generator change, and the generator fails loudly until then.
- Shared fixtures (diagram-contract 10) still test the JSON on both sides.

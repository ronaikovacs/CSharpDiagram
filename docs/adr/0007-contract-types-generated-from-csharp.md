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

Option 1. The C# records are the single definition. The generator is chosen in spike T-0004 (candidates: a small Roslyn- or reflection-based generator in the repo, or an existing tool such as TypeGen / NJsonSchema). Generated files are committed and marked as generated; CI fails if regeneration changes them.

## Consequences

- One place to change the contract.
- The C# records must be shaped for clean TypeScript (camelCase JSON, string enums, discriminated unions via a `kind`/`type` property).
- Shared fixtures (diagram-contract 10) still test the JSON on both sides.

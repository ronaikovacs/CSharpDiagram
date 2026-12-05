---
id: T-0004
type: spike
phase: 01-planning
module: none
status: doing
priority: high
depends-on: []
---

# T-0004: Generate TypeScript types from C# contract records

## Description

Pick the generator for ADR 0007: C# records in `Csd.Core.Contracts` → `packages/contract/src/*.ts`. Must handle: records, optional properties (omitted, not `null`), string enums in camelCase, discriminated unions (`CanvasEdit` by `kind`, messages by `type`), arrays, nested records. Candidates: own small generator (reflection or Roslyn source reading) as a `dotnet` tool in the repo; TypeGen; NJsonSchema via JSON Schema.

## Acceptance criteria

- [ ] Prototype generating `Point`, `Side`, `Edge` and two `CanvasEdit` kinds.
- [ ] `System.Text.Json` options that produce matching JSON (polymorphism with `JsonDerivedType` / discriminator).
- [ ] Result section: chosen generator, build integration (when it runs, CI drift check).
- [ ] ADR 0007 updated with the choice.

## Notes

## Result

*Filled in when the task is done (spikes: findings, chosen option, links to ADR changes).*

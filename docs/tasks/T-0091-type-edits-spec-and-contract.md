---
id: T-0091
type: task
phase: 13-adding-types
module: contracts
status: review
priority: high
depends-on: []
---

# T-0091: Spec and contract for `addType`, `deleteType`, `removeBaseType`

## Description

Write the three edits and `NewTypeShape` into diagram-contract 5.1/5.2 and the C# contract records; regenerate `@csd/contract`.

See [phase 13](../plan/13-adding-types.md).

## Acceptance criteria

- [x] diagram-contract 5.1 lists the edits; 5.2 has their rules and `invalidEdit` cases (D-177–D-181).
- [x] C# records and generated TS types match; contract tests updated.
- [x] Protocol stays 0.1.

## Notes

- `NewTypeShape` (C# enum, TS union) adds `enum` to `TypeShape`; `setTypeKind` is unchanged.
- Rules in diagram-contract 5.2; `EditResult.added` covers `addType`.
- Until T-0092/T-0093 land, the engine answers the new kinds with `invalidEdit` ("not supported yet"); golden cases are deferred to those tasks.

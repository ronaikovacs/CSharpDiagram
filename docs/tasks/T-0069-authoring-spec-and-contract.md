---
id: T-0069
type: task
phase: 11-diagram-authoring
module: contracts
status: todo
priority: high
depends-on: []
---

# T-0069: Spec and contract for the new edits and model fields

## Description

Write the spec changes for phase 11 before any code (D-100–D-106): csd-syntax (`NoEdge` on nested types dropped; how renames, multiplicity and kind changes rewrite the declaration), diagram-contract 5.1 (the eight new edits and their rules; the edit result's `renamed` ids) and 4 (new model fields: file settings, box kind and access, member line access, current multiplicity and whether it can be changed), app-decisions. csd-syntax: the `NoEdge` row and 5.4 for D-105, with a new warning code; D-108: name and type come first; multiplicity arguments and `Label` text are secondary and removed by the new edits. Add the C# records and regenerate `@csd/contract`.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [ ] Spec and contract text written and approved by the user.
- [ ] C# contract records added; `npm run generate:contract` output committed; contract tests updated.
- [ ] Changes are additive; protocol version 0.1 kept (D-107).

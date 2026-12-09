---
id: T-0069
type: task
phase: 11-diagram-authoring
module: contracts
status: review
priority: high
depends-on: []
---

# T-0069: Spec and contract for the new edits and model fields

## Description

Write the spec changes for phase 11 before any code (D-100–D-106): csd-syntax (`NoEdge` on nested types dropped; how renames, multiplicity and kind changes rewrite the declaration), diagram-contract 5.1 (the eight new edits and their rules; the edit result's `renamed` ids) and 4 (new model fields: file settings, box kind and access, member line access, current multiplicity and whether it can be changed), app-decisions. csd-syntax: the `NoEdge` row and 5.4 for D-105, with a new warning code; D-108: name and type come first; multiplicity arguments and `Label` text are secondary and removed by the new edits. Add the C# records and regenerate `@csd/contract`.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [x] Spec and contract text written (diagram-contract 4, 4.1, 4.2, 5.1, 5.2, 6.2, 7.1; csd-syntax 4.2 `NoEdge`, 4.3, 4.5, 5.4; app-decisions). User approval pending: written in night mode, see the night report.
- [x] C# contract records added; `npm run generate:contract` output committed; contract tests updated.
- [x] Changes are additive; protocol version 0.1 kept (D-107).

## Notes

- The engine already fills the new model fields (`settings`, `access`, `shape`, `canSetMultiplicity`) through `Diagram.Internal.AuthoringState`, so the engine tasks only add edit handlers.
- The canvas already applies `renamed` to its selection (`MessageBridge`, `canvas.ts`); T-0077 adds the host side that sends it.
- `GoldenFileCoversEveryEditKind` lists the eight new kinds as pending; T-0070, T-0072, T-0074 and T-0076 each remove theirs when they add golden cases.
- New decisions D-109–D-112 in the phase doc.

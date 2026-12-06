---
id: T-0021
type: task
phase: 04-module-diagram
module: Diagram
status: doing
priority: high
depends-on: [T-0020]
---

# T-0021: Boxes, headers, member lines and text measurement

## Description

`TextMeasurer` (diagram-contract 8: monospace, wide characters count twice), `MemberFormatter` (3.6, UML and C# style, `{readOnly}`, `«event»`, visibility symbols, `void` hidden in UML), `BoxBuilder`: headers (3.7 stereotypes, generics, italic/underline, nested names 5.4, `ShowTypeVisibility`), compartments (attributes, operations, literals; empty ones omitted; members drawn as edges not listed), `top` and `baseline` offsets, sizes, `Size`, `Collapsed`, `Color` (normalized fill), `doc`, `source`.

## Acceptance criteria

- [x] Every row of the 3.6 table in both styles; every row of the 3.7 table.
- [x] A member drawn as an edge is not listed; with `NoEdge`, an undeclared type or a hidden target it is listed.
- [x] Box geometry follows the *Geometry conventions* of the contract; header and member texts of the AbstractFactory fixture equal `AbstractFactory.model.json`.
- [x] Wide characters count twice.

## Notes

Decisions D-30, D-31 (see the phase doc). Edges stay unrouted until T-0023.

## Result

`TextMeasurer`, `MemberFormatter`, `BoxBuilder` in `Diagram.Internal`; tests in `tests/Csd.Core.Tests/Diagram/BoxTests.cs`.

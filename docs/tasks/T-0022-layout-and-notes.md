---
id: T-0022
type: task
phase: 04-module-diagram
module: Diagram
status: doing
priority: medium
depends-on: [T-0021]
---

# T-0022: Auto-placement and notes

## Description

`IAutoLayout` with `GridLayout` (contract *Geometry conventions*): positioned boxes stay, the others fill free grid cells in file order. Notes: file notes at their absolute position, type and member notes relative to the type's box (4.1), sizes from the text (multi-line), connectors from the owner (box border, or the member line / role name) to the note. Note ids (3.2).

## Acceptance criteria

- [x] Unpositioned boxes never overlap positioned boxes, notes or each other; placement is deterministic.
- [x] Note bounds and ids of the AbstractFactory fixture equal `AbstractFactory.model.json` (sizes may differ only by text metrics).
- [x] Connectors start on the owner's border and end on the note's border.

## Notes

Decision D-33. The fixture note sizes and the Application connector x differ (hand-written fixture; P-01).

## Result

`IAutoLayout`, `GridLayout`, `NotePlacer` in `Diagram.Internal`; `Position` applied in `BoxBuilder`; tests in `LayoutAndNoteTests.cs`.

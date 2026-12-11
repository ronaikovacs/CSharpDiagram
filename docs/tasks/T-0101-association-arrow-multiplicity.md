---
id: T-0101
type: task
phase: 14-renaming-and-constructors
module: diagram
status: review
priority: medium
depends-on: [T-0098]
---

# T-0101: Diagram, export, canvas: association arrow head, multiplicity 1 hidden

## Description

An open arrow head at the target of plain associations (D-185) in the canvas and the SVG export; a derived multiplicity of 1 is not shown (D-186).

See [phase 14](../plan/14-renaming-and-constructors.md).

## Acceptance criteria

- [x] Canvas and export draw the same marker (export parity test).
- [x] `1` not shown; `0..1`, `*` and explicit overrides shown.
- [x] The member popup reads the current multiplicity from the edge's `spec`, not the label (a derived `1` has no label).
- [x] Target labels stay clear of the new arrow head.
- [x] Tests updated; checked in the dev harness.

## Notes

- Canvas and export use the existing `csd-arrow` marker (the dependency's) at the target of plain associations; the export parity test and the SVG golden cover it.
- A derived multiplicity `1` gives no label; an explicit one (`[Aggregation("1")]`, format 0.1 `Association("1")`) is drawn as written.
- D-189: target labels of a plain association start past the arrow head (10 along the line, the marker's length) instead of moving further sideways; aggregation and composition labels stay where they were.
- The member popup takes the multiplicity from the edge's `spec` (diagram-contract 4.2), the label only for members without one.
- Checked in the dev harness: the arrow is drawn at `IGuiFactory`, no `1` label.
- Review: no blockers; minors applied (spec first in the popup, D-188/D-189 in the phase table, tests for the owner end and an override label). `ArrowLength` in LabelPlacer repeats the marker size; the label tests catch a change.

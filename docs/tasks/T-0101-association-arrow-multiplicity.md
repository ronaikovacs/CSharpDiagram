---
id: T-0101
type: task
phase: 14-renaming-and-constructors
module: diagram
status: todo
priority: medium
depends-on: [T-0098]
---

# T-0101: Diagram, export, canvas: association arrow head, multiplicity 1 hidden

## Description

An open arrow head at the target of plain associations (D-185) in the canvas and the SVG export; a derived multiplicity of 1 is not shown (D-186).

See [phase 14](../plan/14-renaming-and-constructors.md).

## Acceptance criteria

- [ ] Canvas and export draw the same marker (export parity test).
- [ ] `1` not shown; `0..1`, `*` and explicit overrides shown.
- [ ] The member popup reads the current multiplicity from the edge's `spec`, not the label (a derived `1` has no label).
- [ ] Target labels stay clear of the new arrow head.
- [ ] Tests updated; checked in the dev harness.

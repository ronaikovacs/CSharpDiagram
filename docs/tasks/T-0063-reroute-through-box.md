---
id: T-0063
type: bug
phase: 99-maintenance
module: editing
status: review
priority: high
depends-on: [T-0062]
---

# T-0063: Collapsing segments: start side follows the line, exact collapse

## Description

Reported by the user on 2026-12-08 while testing T-0062: after moving MacCheckbox above ICheckbox, its line still left from MacCheckbox's top (`From(Side.Top)`) and looped round. Dragging the long segment over the short one (to collapse them and make the line start at the bottom) made the segments jump back and the loop longer.

Cause: the collapsed path went up out of the top and straight back down through MacCheckbox. The engine kept `From(Side.Top)`; canonical form turned the reversal into a minimum stub, and the router drew a new loop.

## Acceptance criteria

- [x] A rerouted path that runs back through its source box starts where it last leaves it; one that enters its target box early ends where it first enters it (D-92; spec first).
- [x] A dragged middle segment snaps onto a parallel segment of the same route (D-93).
- [x] Engine and canvas tests; all suites green.

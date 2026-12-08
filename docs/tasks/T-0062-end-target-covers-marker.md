---
id: T-0062
type: bug
phase: 99-maintenance
module: canvas
status: review
priority: high
depends-on: [T-0061]
---

# T-0062: The end drag target covers the whole arrow head

## Description

Reported by the user on 2026-12-08 while testing T-0061: the invisible drag target of a line end should cover the whole arrow head, not only a small circle on the end point.

## Acceptance criteria

- [x] Where an end has a marker, a band over the marker (its length, its width plus 2 units each side) starts the end drag (D-91).
- [x] Selected edges have the same targets under their visible handles.
- [x] Render test; checked in the dev harness for a triangle, an open arrow and a diamond.

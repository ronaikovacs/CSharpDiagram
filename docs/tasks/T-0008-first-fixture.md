---
id: T-0008
type: task
phase: 01-planning
module: none
status: doing
priority: high
depends-on: []
---

# T-0008: First fixture: AbstractFactory

## Description

Create `tests/fixtures/AbstractFactory.csd` (copy of the example) and a hand-written `tests/fixtures/AbstractFactory.model.json` following diagram-contract 4, with geometry taken from `examples/AbstractFactory/AbstractFactory.svg` and default text metrics (diagram-contract 8). This unblocks the canvas (phase 07) before the engine exists. Later the engine generates this file and differences are reviewed by hand.

## Acceptance criteria

- [ ] Fixture files exist; the JSON validates against the contract types once phase 02 is done.
- [ ] Every element of the SVG mock-up is in the JSON: 12 boxes, all edges with labels, 3 notes.
- [ ] A short `tests/fixtures/README.md` explains the fixture format (diagram-contract 10).

## Notes

## Result

*Filled in when the task is done (spikes: findings, chosen option, links to ADR changes).*

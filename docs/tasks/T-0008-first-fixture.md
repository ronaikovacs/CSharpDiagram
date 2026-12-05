---
id: T-0008
type: task
phase: 01-planning
module: none
status: review
priority: high
depends-on: []
---

# T-0008: First fixture: AbstractFactory

## Description

Create `tests/fixtures/AbstractFactory.csd` (copy of the example) and a hand-written `tests/fixtures/AbstractFactory.model.json` following diagram-contract 4, with geometry taken from `examples/AbstractFactory/AbstractFactory.svg` and default text metrics (diagram-contract 8). This unblocks the canvas (phase 07) before the engine exists. Later the engine generates this file and differences are reviewed by hand.

## Acceptance criteria

- [x] Fixture files exist; the JSON validates against the contract types once phase 02 is done.
- [x] Every element of the SVG mock-up is in the JSON: 12 boxes, all edges with labels, 3 notes.
- [x] A short `tests/fixtures/README.md` explains the fixture format (diagram-contract 10).

## Notes

## Result

Done on 2026-12-05.

**Files:**

- [`tests/fixtures/AbstractFactory.csd`](../../tests/fixtures/AbstractFactory.csd): a copy of the example.
- [`tests/fixtures/AbstractFactory.model.json`](../../tests/fixtures/AbstractFactory.model.json): a hand-written `RenderResult`.
- [`tests/fixtures/README.md`](../../tests/fixtures/README.md): the fixture format and how this fixture was made.

**Coverage:** every element of `AbstractFactory.svg` is in the JSON:

- **12 boxes:** headers, stereotypes, fills, `sized` for Application, `collapsed` for AppConfig, the static member underlined, doc summaries, and source ranges.
- **12 edges:** 6 realizations, 4 dependencies, the `_factory` association and the `_button` aggregation, with their 4 labels.
- **3 notes:** two with connectors, and the file note.

**Validation:** the ts blocks of diagram-contract 3–4, plus `Diagnostic` and `RenderResult`, were extracted into a scratch file. `tsc` (repo `tsconfig.base.json`, strict, `exactOptionalPropertyTypes`) type-checks the fixture as a `RenderResult` and passes. A deliberately broken copy (`"kind": "klass"`) fails. Validation against the generated `@csd/contract` types follows in phase 02.

**Spec clarification (diagram-contract 4.2):** two points were not exact enough to write the `_button` aggregation, so I clarified them in the spec:

- `routed` counts the anchor plus one point per `Draw` number.
- `points` keeps the end of the `Draw` path even when the automatic part continues straight on. Otherwise the canvas could not tell where the written path ends.

**Known deviation:** the box sizes come from the hand-drawn SVG, not from the default text metrics. The first engine-generated version will differ there (see the fixtures README).

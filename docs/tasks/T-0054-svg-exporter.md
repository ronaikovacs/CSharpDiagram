---
id: T-0054
type: task
phase: 10-module-export
module: export
status: review
priority: high
depends-on: []
---

# T-0054: `SvgExporter` with golden test

## Description

`Csd.Core.Export.SvgExporter.Export(model, metrics)`: a standalone SVG drawn like the canvas (D-79). See the contract in [10-module-export.md](../plan/10-module-export.md).

## Acceptance criteria

- [x] The AbstractFactory fixture model exports to a golden SVG that renders like `examples/AbstractFactory/AbstractFactory.svg`.
- [x] The SVG is well-formed XML, has no external references (only `url(#…)`), and escapes text.
- [x] Unit tests for collapsed and filled boxes, notes with connectors, qualifiers, labels, italic/underline, an empty model.

## Notes

- 2026-12-07: `SvgExporter` builds the document with `System.Xml.Linq` (escaping), mirrors `render.ts` without the interactive parts (D-79). Golden file `tests/fixtures/export/AbstractFactory.svg` (regenerate with `CSD_UPDATE_GOLDEN=1`), 11 unit tests.
- Parity: `packages/canvas/test/exportParity.test.ts` checks that the golden file draws exactly the canvas's shapes, text and positions for the same model, so the two renderers cannot drift apart unnoticed.
- Checked in a browser: the golden file renders like `examples/AbstractFactory/AbstractFactory.svg` (canvas colours, not the example's hand-picked fills).
- Review: the view box lost its right/bottom margin when the diagram started left of x = 20 or above y = 20; fixed in the exporter and in `render.ts` (the canvas drops the view box on screen, so nothing changes there). The parity test also checks that the export's colours are the canvas's light fallbacks.

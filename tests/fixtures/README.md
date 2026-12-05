# Fixtures

Shared test data for the engine, the canvas and the host ([diagram-contract.md 10](../../docs/diagram-contract.md#10-fixtures-and-parallel-work)).

| File | Content | Used by |
|---|---|---|
| `<name>.csd` | Input text | Engine golden tests |
| `<name>.model.json` | Expected `RenderResult` (diagram-contract 6.2) for the default text metrics (diagram-contract 8): `documentVersion` 1, the `DiagramModel` (4), the diagnostics | Engine golden tests; canvas dev harness; host stub engine |
| `<name>.edits.json` | List of `{ edit: CanvasEdit, expected: string }` (expected = the full text after the edit) | Engine edit tests (from phase 05) |

Rules:

- Ids follow diagram-contract 3.2, for example `Examples.AbstractFactory.Application::CreateUI()`, `realization:Examples.AbstractFactory.WinFactory->IGuiFactory` and `note:file#0`.
- `source` ranges are 0-based lines and UTF-16 columns of the `.csd`.
  - A box's range runs from its first attribute line to its closing brace.
  - A member's range covers the member line, without its indentation.
- The JSON uses 2-space indentation and LF line endings, so diffs stay readable.
- Once the engine renders fixtures (phase 04 and later), it **generates** the `.model.json`. Differences are reviewed by hand before the file is updated.

## AbstractFactory

`AbstractFactory.csd` is a copy of [examples/AbstractFactory](../../examples/AbstractFactory/AbstractFactory.csd).

`AbstractFactory.model.json` was **written by hand** (task T-0008), with the geometry taken from the hand-drawn [AbstractFactory.svg](../../examples/AbstractFactory/AbstractFactory.svg):

- **Contents:** 12 boxes, 12 edges (6 realizations, 4 dependencies, 1 association, 1 aggregation) with 4 labels, and 3 notes.
- **Box sizes:** these come from the SVG, not from the text metrics. The engine will compute different widths (for example 197.5 instead of 214 for IGuiFactory), so expect the first generated version to differ in sizes and in everything that depends on them.
- **Anchor positions** of automatically routed ends are computed from the SVG points and rounded to 4 decimals.
- **The aggregation `_button`** keeps the end of its `Draw(20, 760)` path, `(930, 20)`, as a point even though the line runs straight on to `(1060, 20)` (diagram-contract 4.2).

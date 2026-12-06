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

`AbstractFactory.model.json` is the **engine's output** for it (a golden file). It replaced the hand-written version of task T-0008 on 2026-12-07 (P-01; the old file is in git history). To regenerate it after an intended change, run `CSD_UPDATE_GOLDEN=1 dotnet test` and review the diff.

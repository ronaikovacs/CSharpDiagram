# Phase 10 — Module: Export

> Code: `Csd.Core.Export` + command in `packages/vscode` · Status: **done** · Signed off by the user on 2026-12-08 (all tasks done; contract written 2026-12-07; decisions D-79..D-82 are the user's to review).

## Goal

Export a diagram as a standalone SVG file.

## Entry criteria

- Phase 01 signed off; dependencies done: Contracts; the engine host (06) and the VS Code extension (08) for wiring.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** rendering a `DiagramModel` to SVG with the same look as the canvas (markers, dashed lines, notes, underline/italic), embedded font settings; `Export` in the Service and the `diagram/export` request; the *Export as SVG* command, the canvas `export` message and the save dialog in VS Code. This phase owns export end to end.
- **Out:** Mermaid export (later).

**Depends on:** Export module: Contracts. Wiring: Service (phase 06) and `packages/vscode` (phase 08).

**Owned data:** None.

**Key interfaces (names, detailed at phase start):** `SvgExporter`.

**Rough scope:** Small.

**Acceptance criteria (high level)**

- Exporting the AbstractFactory fixture produces an SVG that renders like `examples/AbstractFactory/AbstractFactory.svg`.
- The SVG has no external references and opens in browsers.

## Contract

| Command (host) | Engine request | Result |
|---|---|---|
| *Export as SVG* (canvas context menu, diagram title bar `...` menu, palette) | `diagram/export` | the SVG text; the host asks where to save it |

The records `ExportParams(Uri, Text, Metrics, Format)` and `ExportResult(Content)` exist since phase 02 (diagram-contract 6.2); the canvas already sends `export` (7.2).

### Public types (`Csd.Core.Export`)

```csharp
public static class SvgExporter
{
    /// A standalone SVG of the model, drawn as the canvas draws it in the light theme (D-79).
    public static string Export(DiagramModel model, TextMetrics metrics);
}
```

`CsdService.Export(ExportParams, CancellationToken)` parses and renders the text (as `Render`) and passes the model to `SvgExporter`. A text with nothing to draw (no model) gives `UnreadableText` (-32011) (D-81).

Internals: none needed; the exporter builds the document with `System.Xml.Linq`, which escapes text and attributes. It mirrors `packages/canvas/src/render.ts` (same element order, class names, markers and text positions) without the interactive parts. No GoF pattern is needed: one function from model to text.

**Depends on:** Contracts (as in architecture.md).

### Decisions

| Id | Decision | Where |
|---|---|---|
| D-79 | The SVG looks like the canvas in the light theme: the canvas's fallback colours, fixed (no theme variables), in an embedded `<style>` with the canvas's class names; a white background. Left out: selection, handles, hit paths, `data-*` attributes. Kept: doc comments as `<title>` tooltips. `width`/`height` equal the view box, so it opens at 100 %. | Export |
| D-80 | The host sends the canvas's last metrics, so the file has the same box sizes as the screen; the defaults when no canvas has reported. The font is named, not embedded (no external references; it falls back to `monospace`). | VS Code |
| D-81 | A text with syntax errors that still draws exports what the canvas shows; a text with nothing to draw gives `UnreadableText`. | Service |
| D-82 | Save dialog: `<name>.svg` next to the `.csd`; the file is written with `workspace.fs` (UTF-8). A short message names the file afterwards. | VS Code |

## Tasks

| Id | Title | Depends on |
|---|---|---|
| [T-0054](../tasks/T-0054-svg-exporter.md) | `SvgExporter` with golden test | — |
| [T-0055](../tasks/T-0055-export-engine.md) | `CsdService.Export` and `diagram/export` | T-0054 |
| [T-0056](../tasks/T-0056-export-command.md) | VS Code: *Export as SVG* | T-0055 |

## Agents and handoffs

| Step | Role | Input | Output (handoff artifact) |
|---|---|---|---|
| 1 | Architect / designer | This outline, specs, ADRs | *Contract* section added to this doc: public types and their responsibilities; tasks `T-NNNN` created in `docs/tasks/` |
| 2 | Implementer | One task file | Code + unit tests on a short-lived branch; task status `review` |
| 3 | Tester | Task acceptance criteria | Additional tests (golden tests on fixtures where relevant); test notes in the task file |
| 4 | Reviewer | Diff, task, architecture rules | Review notes; task `done` or back to step 2 |

Parallelism only for tasks that touch separate files. **Final say:** the user. Stop and ask when the spec is ambiguous, when a change needs a new module dependency (ADR), or when the contract (diagram-contract.md) has to change.

## Exit criteria

- All tasks of this phase `done`; acceptance criteria above met.
- `dotnet build`, `dotnet test`, `npm run typecheck`, `npm run build`, `npm test` pass; architecture tests pass.
- Specs updated where the implementation clarified them.
- User sign-off.

# Phase 05 — Module: Editing

> Code: `Csd.Core.Editing` · Status: **done** · Signed off by the user on 2026-12-07. (all tasks done 2026-12-07, PRs #16–#18.)

## Goal

Turn canvas edits into minimal text edits on the `.csd`, keeping the user's formatting, comments and attribute order.

## Entry criteria

- Phase 01 signed off; dependencies done: Contracts, Model, Diagram.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** one handler per `CanvasEdit` kind (Command, ADR 0009) and `batch`; adding/replacing/removing single attributes in place; converting absolute canvas coordinates to stored ones (relative notes, label offsets); converting a drawn polyline to `From` + `Draw` in canonical form (csd-syntax 4.7) with jog threshold, minimum stub and grid; generic vs. string type-level form (setting); `using Csd;` and qualified names on clashes (4.1); merging batch results into non-overlapping `TextEdit[]`.
- **Out:** model changes from code (Conversion).

**Depends on:** Contracts, Model, Diagram.

**Owned data:** None.

**Key interfaces (names, detailed at phase start):** `EditApplier` (`text` + `CanvasEdit` + settings → `TextEdit[]`), `IEditHandler<TEdit>`, `RouteCanonicalizer`, `AttributeWriter` (in `Editing.Internal`).

**Rough scope:** Medium–large. Technique from spike T-0002: span-based `TextEdit`s computed from a fresh Roslyn parse of the text (no tree rewriting); the Csd attribute name list comes from one shared place.

**Acceptance criteria (high level)**

- Each edit kind has golden tests: `.csd` + edit → expected text (fixture `*.edits.json`).
- Formatting, comments and attribute order outside the changed attribute are unchanged.
- Every canonical-form rule of csd-syntax 4.7 has a test.
- Applying the returned edits and re-rendering shows the intended change (round-trip test through Diagram).

## Contract

Written 2026-12-06 at the start of the phase (overnight run; decisions D-36..D-40 below and in the night report). Namespace `Csd.Core.Editing`; implementation in `Csd.Core.Editing.Internal`. Editing uses Contracts (`CanvasEdit`, `EditSettings`, `TextEdit`, `TextMetrics`, `ErrorCodes`), Model (`CsdParser`, `CsdModel`, attribute syntax nodes) and Diagram (`DiagramBuilder` for ids, current geometry and `EdgeOrigin`s).

### Entry point

```csharp
public static class EditApplier
{
    // Stateless: parses `text`, renders it, applies the edit, returns minimal text edits against `text`.
    public static EditOutcome Apply(string text, CanvasEdit edit, EditSettings settings, TextMetrics metrics, CancellationToken cancellationToken = default);
}

public sealed record EditOutcome(IReadOnlyList<TextEdit> Edits, EditError? Error = null);   // Error set → Edits empty
public sealed record EditError(int Code, string Message);   // ErrorCodes.InvalidEdit or ErrorCodes.UnreadableText (diagram-contract 9.2)
```

### Internal parts

| Type (in `Editing.Internal`) | Pattern | Does |
|---|---|---|
| `EditContext` | — | One parse + one render of the text: `CsdModel`, `DiagramResult`, lookups by box/edge/note/member id, newline style, settings. |
| `Handlers` (a table: edit type → handler) + one handler per edit kind | Command (ADR 0009) | Turns one `CanvasEdit` into a new text, using `AttributeWriter`. Unknown ids or edits that do not apply → `invalidEdit`. |
| `AttributeWriter` | — | Span-based changes from spike T-0002: set (replace arguments or add), remove, add to an existing list or a new list, file-level `[diagram: …]`, `using Csd;`, qualified names on clashes (csd-syntax 4.1). Attribute names come from `DiagramAttributeCatalog`. |
| `Coordinates` | — | Absolute → stored: rounding to whole units, grid snapping, relative notes, label offsets from the edge midpoint. |
| `RouteCanonicalizer` | — | Polyline → `From` side/position + canonical `Draw` path (csd-syntax 4.7: jogs, zero segments, minimum stub, tail, automatic route, grid). |
| `TextDiff` | — | Original text + final text → non-overlapping, sorted `TextEdit[]` (line-based LCS, then trimmed per hunk). |

### Decisions taken at phase start (overnight run, all reversible)

| Id | Decision | Affects |
|---|---|---|
| D-36 | Handlers produce the **new text**, not `TextEdit`s; `batch` applies sub-edits one after another (each against the text left by the previous one, ids re-resolved on a fresh parse), and `TextDiff` turns original → final text into the returned edits. Simpler and always non-overlapping; diagram-contract 5.2 is updated to match. | Editing, Engine host |
| D-37 | Errors are returned in `EditOutcome.Error` (no exceptions across the module boundary); Engine host maps them to JSON-RPC errors. Text with syntax errors that still has a model is edited; only text without any type declarations and with errors is `unreadableText`. | Editing, Engine host |
| D-38 | `show` removes `Hide` when the element itself carries it; otherwise, if the element is hidden through a container, it adds `Show`; on a visible element it does nothing (empty edits, no error). `hide` on a nested type that carries `Show` removes the `Show` and, if it is still visible, adds `Hide`. | Editing |
| D-39 | New attributes go into the element's first untargeted list that already holds a diagram attribute, else into a new list on its own line above the declaration (after the doc comment). A list left empty is removed with its line. | Editing |
| D-40 | `rerouteEdge`: `To` is written only when the polyline's last point differs from the router's anchor for that edge by more than half the jog threshold; an existing `To` is kept otherwise. | Editing |
| D-41 | A type-level attribute belongs to an edge when its target text matches the edge's target (whitespace ignored) or has the same simple name and the same type arguments, compared the same way (`IRepo<Order>` ≠ `IRepo<Customer>`, csd-syntax 4.4); `resetAnchor` on `from` also removes the edge's `Draw` (a `Draw` needs a `From`); anchor position 0.5 is not written. | Editing |
| D-42 | `setEdgeKind`: `none` replaces an existing kind attribute with `NoEdge`; `association` renames a kind attribute that has multiplicity arguments to `Association(…)` (keeps them) and removes it otherwise; renaming keeps a `Csd.` qualifier. T-0026 and T-0027 merge as one PR (review fixes touch both). | Editing |

## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0025](../tasks/T-0025-editing-core-and-box-edits.md) | Edit applier, context, attribute writer, text diff, box edits | — |
| [T-0026](../tasks/T-0026-note-and-visibility-edits.md) | Note edits, hide and show | T-0025 |
| [T-0027](../tasks/T-0027-edge-attribute-edits.md) | Anchors, labels, edge kinds, reset route; type-level forms | T-0025 |
| [T-0028](../tasks/T-0028-route-canonicalizer.md) | Route canonical form and `rerouteEdge` | T-0027 |
| [T-0029](../tasks/T-0029-batch-golden-roundtrip.md) | `batch`, golden edit fixtures, round trip through Diagram | T-0026, T-0028 |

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
- `dotnet build`, `dotnet test` pass; architecture tests pass.
- Specs updated where the implementation clarified them.
- User sign-off.

# Phase 04 — Module: Diagram

> Code: `Csd.Core.Diagram` · Status: **done** · Signed off by the user on 2026-12-07. (contract detailed 2026-12-06, overnight run.)

## Goal

Turn a `CsdModel` into a `DiagramModel` with complete geometry: boxes, compartments, edges with routes and labels, notes.

## Entry criteria

- Phase 01 signed off; dependencies done: Contracts, Model.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** edge derivation (csd-syntax 5: associations with multiplicities and qualifiers, generalization, realization, nesting, dependencies by source); hierarchical visibility and dependency settings (4.5); member display and box headers (3.6, 3.7) in both member styles; text measurement from `TextMetrics`; box sizing; auto-placement of boxes without `Position`; anchors (4.6); route construction from `From` + `Draw` and automatic completion (4.7); label and note placement; hidden-element list; the csd-syntax 2–4 diagnostics that need edges or visibility (see phase 03).
- **Out:** writing routes back (Editing); SVG (Export).

**Depends on:** Contracts, Model.

**Owned data:** None beyond the produced `DiagramModel`.

**Key interfaces (names, detailed at phase start):** `DiagramBuilder` (`CsdModel` + `TextMetrics` → `DiagramModel`), `EdgeDeriver`, `IEdgeRouter`, `IAutoLayout` (Strategy, ADR 0009), `TextMeasurer`.

**Rough scope:** Large. Routing per spike T-0003: own orthogonal visibility grid + A* (bend penalty, multi-source/target anchor choice, hierarchy side preference, anchor spreading, windowed grid). Tuning needed for crossings and nudging of parallel segments. `IAutoLayout`: grid placement for unpositioned boxes. Auto-arrange (MSAGL adapter, ADR 0010) is after v1 and not part of this phase.

**Acceptance criteria (high level)**

- The AbstractFactory fixture renders with the same structure and ids as the hand-written `.model.json`; geometry differs where the text metrics give other sizes (tests/fixtures/README.md). After review, the engine output replaces the hand-written file and becomes the golden file.
- Every edge rule in csd-syntax.md 5 has a test, incl. "member shown as edge is not listed in the box".
- Routes follow `From` + `Draw` exactly; automatic parts never cross the source or target box.
- Rendering the same text twice gives identical output (deterministic).

## Contract

Written 2026-12-06 at the start of the phase (overnight run; decisions D-19..D-23 are listed at the end and in the night report). Namespace `Csd.Core.Diagram`; implementation in `Csd.Core.Diagram.Internal`. Diagram uses Contracts (the `DiagramModel` records, `TextMetrics`, `Diagnostic`) and Model (`CsdModel` and its records). No Roslyn (architecture test).

### Entry point

```csharp
public static class DiagramBuilder
{
    // Deterministic: the same model and metrics always give the same result.
    public static DiagramResult Build(CsdModel model, TextMetrics metrics, CancellationToken cancellationToken = default);
}

public sealed record DiagramResult(
    DiagramModel Model,                       // diagram-contract 4
    IReadOnlyList<Diagnostic> Diagnostics,    // Diagram's own (CSD0100–0199); Service merges them with Model's
    IReadOnlyList<EdgeOrigin> Origins);       // one per edge in Model.Edges, same order; for Editing

// Where an edge's attributes live in the text (Editing writes From/To/Draw/Label there).
public sealed record EdgeOrigin(
    string EdgeId,
    string OwnerId,                           // type id (type-level and nesting edges) or member id (member edges)
    TypeRef? Target);                         // type-level edges: the target as in the base list / reference; else null
```

### Pipeline (internal, one class per step)

| Step | Type (in `Diagram.Internal`) | Does |
|---|---|---|
| 1 | `TypeResolver` | Resolves a `TypeRef` to a declared type id: usings (aliases included), enclosing namespaces, nested types, generic arity (csd-syntax 4.4 *Matching*). Unresolved names stay as written. |
| 2 | `VisibilityResolver` | Hierarchical `Hide` / `Show` (4.5); the hidden-element list. |
| 3 | `EdgeDeriver` | Generalization, realization, nesting, associations (unwrapping, multiplicities, qualifiers, edge-kind attributes), dependencies with the hierarchical `ShowDependencies` / `HideDependencies` (5.1–5.4). Edge ids (diagram-contract 3.2), `EdgeOrigin`s, and Diagram's diagnostics. |
| 4 | `BoxBuilder` + `MemberFormatter` + `TextMeasurer` | Headers (3.7, nested names 5.4), member lines in UML or C# style (3.6) minus members drawn as edges, compartments, sizes from `TextMetrics` (diagram-contract 8), `Size`, `Collapsed`, `Color`. |
| 5 | `IAutoLayout` (Strategy) → `GridLayout` | Boxes with `Position` stay; the others are placed in free grid cells. |
| 6 | `IEdgeRouter` (Strategy) → `GridRouter` | Anchors (4.6), `From` + `Draw` expansion (4.7), orthogonal grid A* completion (spike T-0003: bend penalty, multi-source/target anchor choice, hierarchy side preference, windowed grid), anchor spreading, an occupancy penalty against overlapping segments. |
| 7 | `LabelPlacer`, `NotePlacer` | Role names, multiplicities, `Label` offsets, qualifier boxes; notes and their connectors; `bounds`. |

### Geometry conventions (diagram-contract 4, 8)

- Box: header = optional stereotype line + name line, each `lineHeight`, plus one `padding` (split above and below the text); each compartment starts at `top` with a separator and holds one line per member (`baseline` = previous + `lineHeight`), plus `padding` at the end. Width = longest text × `charWidth` + 2 × `padding`; wide characters (outside the fixed-width range) count twice.
- `Size(w, h)` overrides the computed size (no minimum); `Collapsed` drops the compartments.
- Unpositioned boxes: a grid of cells (widest box + 60 by tallest box + 60) starting at (40, 40), row-major, skipping cells that overlap positioned boxes or notes.

### Diagnostics owned by Diagram

| Code | Severity | Rule (csd-syntax) |
|---|---|---|
| CSD0100 | warning | `Draw` without `From` for the same edge; the path is ignored and the edge auto-routed (4.7) |
| CSD0101 | warning | `Draw`, `From`, `To` or `Label` on a member that creates no edge (`NoEdge`, type not declared, target hidden) (4.3) |
| CSD0102 | warning | Type-level target that matches no base type and no dependency target; ignored (4.4) |
| CSD0103 | warning | A second `Draw`, `From` or `To` for the same type-level target; the last wins (4.4) |
| CSD0104 | warning | `Show` on a member of a hidden type; ignored (4.5) |
| CSD0105 | warning | `NoEdge` on a nested type; ignored, the nesting edge is drawn (5.4, D-112, phase 11) |

### Patterns

Strategy (ADR 0009): `IEdgeRouter` and `IAutoLayout`, so routing can be tuned and the layout swapped (MSAGL after v1, ADR 0010) without touching edge derivation. Pipeline of small internal steps; `DiagramBuilder` is the only public entry (Facade).

### Decisions taken at phase start (overnight run, all reversible)

| Id | Decision | Affects |
|---|---|---|
| D-19 | `DiagramBuilder` returns `DiagramResult`: the model, Diagram's own diagnostics, and one `EdgeOrigin` per edge (where its attributes live), so Editing needs no second derivation. | Diagram, Editing, Service |
| D-20 | Diagram diagnostic codes CSD0100–CSD0104 as in the table above (CSD0105 added in phase 11). | Diagram |
| D-21 | Auto-placement: grid cells (widest box + 60 × tallest box + 60) from (40, 40), row-major in file order, skipping occupied cells. | Diagram |
| D-22 | Wide characters (East Asian wide/fullwidth, emoji) count as two characters in text measurement. | Diagram, Canvas |
| D-23 | The router adds an occupancy penalty for grid segments used by earlier edges (spike T-0003 weakness). | Diagram |
| D-24 | `DiagramAttribute` gets a `Source` range, so Diagram reports attribute ranges without Roslyn (Model contract addition). | Model, Diagram |
| D-25 | `hidden` lists hidden types and the hidden members of visible types (members of hidden types are implied). | Diagram, Canvas |
| D-26 | An interface extending an interface is a generalization (UML); realization only from a non-interface to an interface. | Diagram |
| D-27 | A dependency edge's id uses the first shown reference as written (unwrapped), e.g. `dependency:A->Invoice` for `Task<Invoice>`. | Diagram, Editing |
| D-28 | CSD0100 (`Draw` without `From`) is checked during edge derivation, not in the router. | Diagram |
| D-29 | A nesting edge suppresses dependency edges between the two types in both directions (5.4 does not say which). | Diagram |
| D-30 | UML `{readOnly}` for properties with `get` and no `set` (`init` counts as read-only); events go in the attributes compartment. | Diagram |
| D-31 | UML parameter directions: `ref` → `inout`, `out` → `out`, `in` → `in`, `params` dropped; conversion operators as `implicit operator(m : Money) : decimal`. | Diagram |
| D-32 | Header height = lines × `lineHeight` + one `padding` (the convention text said padding above and below; the fixture fits neither). Emoji with default emoji presentation count as wide. | Diagram |
| D-33 | Grid layout: columns = ⌈√(unpositioned boxes)⌉; a box and its own notes must clear everything placed by 20. Notes: attached notes in type order, then file notes; size = text + padding like a compartment; connector = straight line through the middle of the shared x or y range, else corner to corner, at the member line when the note is beside the box; none when the note overlaps its box. Notes of members drawn as edges connect to the box until labels exist (T-0024). | Diagram |
| D-34 | Router tuning: hierarchy tree style (leave top, enter bottom) only when the base box is above; overlap with earlier edges costs 1 per unit length; notes are kept clear by 4 (boxes by 12); a self edge defaults to right side → top side at 0.75 (not reported as fixed); route points are snapped to 0.001. Search order: 200-unit window, whole diagram, whole diagram without margins, then an L-shape through the fewest boxes. A box holding a stub (a `Draw` ending inside it) is no obstacle for that edge. | Diagram |
| D-35 | Labels: at an end on a left/right side the role name goes below the line and the multiplicity above, on the outside; on a top/bottom side the role name goes left and the multiplicity right; 6 units from line and border. The owner multiplicity uses the multiplicity slot at the source end (beyond the qualifier box if there is one). A `Label` is anchored `start` at midpoint + offset. The qualifier box sits against the owner's border, centred on the edge start (the line runs under it). Notes on a member drawn as an edge connect to its role name. Edge order is derivation order (the fixture's order is not specified). | Diagram |

**P-01 (decided 2026-12-07):** the engine's output replaced the hand-written `AbstractFactory.model.json`; it is now the golden file.


## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0019](../tasks/T-0019-resolution-and-visibility.md) | Diagram contract types, type resolution and visibility | — |
| [T-0020](../tasks/T-0020-edge-derivation.md) | Edge derivation | T-0019 |
| [T-0021](../tasks/T-0021-boxes-and-members.md) | Boxes, headers, member lines and text measurement | T-0020 |
| [T-0022](../tasks/T-0022-layout-and-notes.md) | Auto-placement and notes | T-0021 |
| [T-0023](../tasks/T-0023-edge-routing.md) | Anchors and orthogonal edge routing | T-0022 |
| [T-0024](../tasks/T-0024-labels-and-golden.md) | Labels, qualifiers, bounds and the fixture golden test | T-0023 |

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

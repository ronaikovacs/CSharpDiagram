# Phase 04 — Module: Diagram

> Code: `Csd.Core.Diagram` · Status: **outline** (detailed at the start of the phase with the module-phase skill).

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

*To be written at the start of the phase: public types, their responsibilities, and examples.*

## Tasks

*Created at the start of the phase in [../tasks/](../tasks/README.md) and listed here.*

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

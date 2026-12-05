# Phase 05 — Module: Editing

> Code: `Csd.Core.Editing` · Status: **outline** (detailed at the start of the phase with the module-phase skill).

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

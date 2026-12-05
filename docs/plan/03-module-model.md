# Phase 03 — Module: Model

> Code: `Csd.Core.Model` · Status: **outline** (detailed at the start of the phase with the module-phase skill).

## Goal

Read `.csd` text into a model of types, members and diagram attributes, with diagnostics, as specified in csd-syntax.md 2–4.

## Entry criteria

- Phase 01 signed off; dependencies done: Contracts.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** Roslyn parsing (`LanguageVersion.Latest`); collecting `[diagram: …]` lists wherever Roslyn attaches them; types (incl. partial merging, nested types, records expanded, delegates), members, modifiers, doc comments; recognizing diagram attributes (unqualified with `using Csd;`, qualified, aliases, optional `Attribute` suffix); argument parsing incl. generic and string type-level forms; the warnings and info messages of csd-syntax.md 2–4 that need only the parsed file (syntax, attribute placement and arguments) — those that need edges or visibility (e.g. route attributes on a member that creates no edge, unknown type-level targets, `Show` inside a hidden type) are reported by Diagram, and Service merges both into `RenderResult.diagnostics`; element ids (diagram-contract 3.2); source ranges.
- **Out:** edges, visibility resolution, geometry (Diagram); writing text (Editing).

**Depends on:** Contracts.

**Owned data:** `CsdModel` (immutable): types, members, attributes with their source spans, file settings, diagnostics. Also the catalogue of Csd attribute names, which Editing uses to recognise diagram attributes (spike T-0002).

**Key interfaces (names, detailed at phase start):** `CsdParser` (text → `CsdModel`), `CsdModel`, `TypeDecl`, `MemberDecl`, `DiagramAttribute`, `FileSettings`; Roslyn walkers in `Model.Internal` (Visitor, ADR 0009).

**Rough scope:** Large: the attribute catalogue (csd-syntax 4.2) and its rules. Golden tests per spec section.

**Acceptance criteria (high level)**

- `examples/AbstractFactory/AbstractFactory.csd` and every code example in csd-syntax.md parse into the expected model.
- Each warning/info rule of csd-syntax.md 2–4 owned by Model has a test.
- Semantic diagnostics (CS0501, CS8968, …) are never reported; syntax errors are.
- Element ids match diagram-contract 3.2.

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

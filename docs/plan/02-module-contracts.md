# Phase 02 — Module: Contracts

> Code: `Csd.Core.Contracts` + `packages/contract` · Status: **outline** (detailed at the start of the phase with the module-phase skill).

## Goal

Define the component contract as C# records and generate the TypeScript types from them, so engine, canvas and host share one definition.

## Entry criteria

- Phase 01 signed off; dependencies done: none (shared kernel).
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** records for everything in [diagram-contract.md](../diagram-contract.md) 3–7 (geometry, ids as strings, `DiagramModel`, `CanvasEdit` union, `TextEdit`, `Diagnostic`, `TextMetrics`, request/result types, host↔canvas messages); JSON serialization options (camelCase, string enums, discriminator `kind` / `type`); the TypeScript generator and its build step.
- **Out:** any logic. Element-id construction lives in Model/Diagram.

**Depends on:** none (shared kernel).

**Owned data:** The contract records only; no state.

**Key interfaces (names, detailed at phase start):** `ProtocolVersion`, `FormatVersion`, `DiagramModel`, `Box`, `Edge`, `Note`, `CanvasEdit` (+ one record per kind), `TextEdit`, `Diagnostic`, `TextMetrics`, `RenderParams` / `RenderResult`, `EditParams` / `EditResult`, `ContractJson` (serializer options).

**Rough scope:** About 40 small records following the record conventions from spike T-0004 (trailing `= null` optionals, `[JsonPolymorphic]` unions named as in TypeScript, enums for string-literal unions). Also: `ContractJson.Options`; the reflection generator `tools/Csd.ContractGen` with `npm run generate:contract`; the drift test; round-trip tests. Adding `tools/Csd.ContractGen` to the architecture tests (Contracts only).

**Acceptance criteria (high level)**

- Every type in diagram-contract.md 3–7 exists in C# and in `@csd/contract`.
- C# serialization of a sample of each type matches the JSON shape in the contract (camelCase, omitted optionals, string enums).
- Regenerating the TypeScript types produces no diff; CI fails on drift.
- Theme colours for the canvas (ADR 0005, contract 7.1) are decided and added, or explicitly postponed. (The conversion requests, incl. adding types, are added in phase 09.)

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
- `dotnet build`, `dotnet test`, `npm run typecheck`, `npm run build`, `npm test` pass; architecture tests pass.
- Specs updated where the implementation clarified them.
- User sign-off.

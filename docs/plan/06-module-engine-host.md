# Phase 06 — Module: Engine host

> Code: `Csd.Core.Service` + `src/Csd.Engine` · Status: **outline** (detailed at the start of the phase with the module-phase skill).

## Goal

Expose the engine as a JSON-RPC process implementing `initialize`, `diagram/render`, `diagram/edit` and `shutdown`/`exit` of diagram-contract 6, through a facade over the modules.

## Entry criteria

- Phase 01 signed off; dependencies done: Contracts, Model, Diagram, Editing.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** `Csd.Core.Service` facade (ADR 0009) with `Render` and `Edit`; `Csd.Engine` console app with StreamJsonRpc over stdio, LSP-style framing; `initialize`, `diagram/render`, `diagram/edit`, `shutdown` / `exit`; cancellation; error codes (9.2); logging to stderr; protocol version check.
- **Out:** document state (the engine is stateless, ADR 0004). The conversion requests and `diagram/export`: phases 09 and 10 each add their Service method and JSON-RPC method on top of this phase.

**Depends on:** Service uses Contracts, Model, Diagram, Editing (Conversion and Export are added in phases 09 and 10); `Csd.Engine` → Service, Contracts only.

**Owned data:** None (stateless).

**Key interfaces (names, detailed at phase start):** `CsdService` (facade), `EngineServer` (JSON-RPC target in `Csd.Engine`).

**Rough scope:** Small–medium. Transport as in spike T-0006: `HeaderDelimitedMessageHandler` + `SystemTextJsonFormatter` with the contract options; `[JsonRpcMethod("diagram/…", UseSingleObjectParameterDeserialization = true)]`; stderr logging; publish with `UseAppHost=false`, `InvariantGlobalization`. Optional Roslyn warm-up after `initialize` (cold parse about 0.3 s).

**Acceptance criteria (high level)**

- An integration test starts `Csd.Engine`, sends `initialize`, `diagram/render` and `diagram/edit` for the fixtures and gets the expected results.
- Cancelled and invalid requests return the error codes of diagram-contract 9.2.
- Architecture tests confirm `Csd.Engine` uses only Service and Contracts.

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

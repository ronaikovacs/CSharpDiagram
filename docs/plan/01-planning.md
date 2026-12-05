# Phase 01 — Planning

> Status: **Done** · Signed off by the user on 2026-12-05 (see [T-0009](../tasks/T-0009-planning-review.md)). Next: phase 02, Contracts.

## Goal

Remove the main technical risks with spikes, provide the first shared fixture, and get the user's sign-off on the module outlines, so module phases can start.

## Entry criteria

- Specs exist: [csd-syntax.md](../csd-syntax.md), [diagram-contract.md](../diagram-contract.md), [app-decisions.md](../app-decisions.md).
- Scaffold builds: `dotnet build Csd.slnx` and `dotnet test Csd.slnx` pass.

## Tasks

| Task | Type | Summary |
|---|---|---|
| [T-0010](../tasks/T-0010-verify-scaffold.md) | chore | Verify the scaffold on a clean clone (build, tests, conventions) |
| [T-0001](../tasks/T-0001-create-github-repo.md) | chore | Create the private GitHub repo and push (needs the user's go-ahead) |
| [T-0002](../tasks/T-0002-spike-roslyn-minimal-edits.md) | spike | Minimal attribute rewriting with Roslyn, formatting preserved |
| [T-0003](../tasks/T-0003-spike-orthogonal-router.md) | spike | Orthogonal router algorithm and auto-layout approach |
| [T-0004](../tasks/T-0004-spike-contract-type-generation.md) | spike | Generate TypeScript types from C# contract records |
| [T-0005](../tasks/T-0005-spike-webview-explorer-drop.md) | spike | Drop from the Explorer into a custom-editor webview |
| [T-0006](../tasks/T-0006-spike-engine-startup.md) | spike | Runtime via .NET Install Tool, engine start, JSON-RPC round trip |
| [T-0007](../tasks/T-0007-node-toolchain.md) | chore | Install Node.js, verify the TypeScript scaffold, commit the lock file |
| [T-0008](../tasks/T-0008-first-fixture.md) | task | First fixture: AbstractFactory `.csd` + hand-written `.model.json` |
| [T-0009](../tasks/T-0009-planning-review.md) | review | Review module outlines and spike results; user sign-off |

T-0002, T-0003, T-0004, T-0007 and T-0008 are independent and can run in parallel (separate scratch folders). T-0005 and T-0006 need Node.js (T-0007). T-0009 runs last.

## Agents and handoffs

| Role | Responsibility | Input | Output |
|---|---|---|---|
| Architect | Runs spikes, proposes options, writes ADR updates | Spike task file | Spike report in the task file (*Result* section), ADR changes |
| Analyst | Keeps vision, phase docs and task index consistent | Spike reports, user answers | Updated docs |
| Reviewer | Checks module outlines against the specs and ADRs | All phase docs | Review notes in T-0009 |

- Spike code lives in a scratch folder and is not merged; only findings, ADR updates and, where useful, a snippet in the task file.
- **Final say:** the user. Stop and ask when a spike result contradicts an ADR or a spec, or when a decision is not covered by the docs.

## Exit criteria

- All planning tasks `done`.
- Spike results recorded; ADRs updated where results changed a decision.
- Every module phase doc has a checked outline.
- User sign-off recorded in T-0009.

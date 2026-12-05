---
id: T-0009
type: review
phase: 01-planning
module: none
status: done
priority: high
depends-on: [T-0002, T-0003, T-0004, T-0005, T-0006, T-0007, T-0008, T-0010]
---

# T-0009: Planning review and sign-off

## Description

Review all module outlines (phases 02–10) against csd-syntax.md, diagram-contract.md, app-decisions.md, the ADRs and the spike results. Fix inconsistencies, then ask the user for sign-off.

## Acceptance criteria

- [x] Every v1 function in vision.md is covered by exactly one module phase.
- [x] Module dependencies in the phase docs match architecture.md and the architecture tests.
- [x] Spike results reflected in ADRs and outlines.
- [x] User sign-off recorded here with the date.

## Notes

- Review by a separate reviewer agent (read-only), 2026-12-05. Round 1 reported 29 findings, round 2 confirmed them resolved and found 5 nits, which are fixed.
- User decisions taken during the review (2026-12-05):
  - **Auto-arrange is after v1.** v1 places unpositioned boxes in a grid; ADR 0010 keeps the MSAGL choice for later (Timing consequence added).
  - **Product name:** "C# Diagram".
  - **`Version` attribute:** written by *Create .csd* only; edits never add or change it.

## Result

Planning docs are consistent. Main changes (19 files under `docs/`):

- **Phase ownership:** 06 has Render/Edit only; 09 and 10 each add their own Service method, JSON-RPC method and command. Phase 10 owns export end to end; the canvas only draws the menu entry and sends the `export` message.
- **Scope after v1:** auto-arrange, "pull in", attribute library, mermaid export (reserved in the contract). Listed in vision.md non-goals and 00-overview assumptions.
- **Phase 08:** setting mapping (`csd.routes.jogThreshold` defaults to the grid size), diagnostics for `.csd` text documents, a manual check on a non-Windows platform before the release candidate.
- **Phase 09:** dependencies corrected; where Update from Code finds `.cs` sources and how *Add to Diagram* is offered are decided at phase start.
- **Diagnostics:** split between Model (03) and Diagram (04); Service merges them.
- **ADRs:** 0003 mentions `InvariantGlobalization`; 0009 lists 17 edit kinds plus `batch` and Adapter (after v1); 0010 written as after v1.
- **Risks** (00-overview): spike results filled in; new accepted risks for render time on large diagrams and untested macOS/Linux.
- **Specs:** csd-syntax 6.1 writes `Version` and `Include`; 5.1 "pull in" after v1; diagram-contract fixture pointer and self-contained executable removed.

**Sign-off:** the user signed off the planning phase on 2026-12-05. Phase 01 is done; phase 02 (Contracts) is next, started with the module-phase skill.

# Plan — Overview

> Status: **Plan signed off 2026-12-05 (M0)** · Phase 02 Contracts signed off 2026-12-06 (M1) · Phases 03–07 signed off 2026-12-07 (M2) · Phase 08 VS Code extension signed off 2026-12-07 (M3) · Phase 09 Conversion signed off 2026-12-08 (M4) · Phase 10 Export signed off 2026-12-08 (M5, v1 release candidate; v0.1.1 released; v0.1.2 released 2026-12-08) · Phase 99 Maintenance in progress · Phase 11 signed off 2026-12-10 (M6; v0.2.0 released 2026-12-10) · Phase 12 signed off 2026-12-10 (M7; shipped in v0.2.0; fixes from its check in v0.2.1) · Phases 13 and 14 signed off 2026-12-11 (M8; v0.3.0 released 2026-12-11) · Phase 15 signed off 2026-12-13 (M9; v0.4.0 released 2026-12-13) · Phase 16 signed off 2026-12-13 (M10; v0.5.0 released 2026-12-13) · Phase 17 signed off 2026-12-15 (M11; v0.6.0 released 2026-12-15) · Phase 18 signed off 2026-12-20 (M12; v1.0.0 on the Marketplace 2026-12-20) · Phases 19 and 20 (Visual Studio) planned 2026-12-20 · Phase 19 signed off 2026-12-21 (M13; local VSIX, not published) · Phase 20 signed off 2026-12-22 (M14; v1.1.0 on both Marketplaces 2026-12-22) · Phase 21 done 2026-12-22 (M15; v1.2.0 on both Marketplaces 2026-12-22) · Phase 22 done 2026-12-26 (M16; v1.3.0 on both Marketplaces 2026-12-26) · Phase 23 done 2026-12-26 (M17; v1.3.1 on both Marketplaces 2026-12-26) · Phase 13 planned 2026-12-10 · Phase 14 planned 2026-12-11 (one release with 13) · Phases for v1 of the VS Code extension. Scope: [vision.md](../vision.md). Structure: [architecture.md](../architecture.md).

## Phases

| # | Phase | Doc | Depends on | Milestone |
|---|---|---|---|---|
| 01 | Planning (spikes, fixtures, sign-off) | [01-planning.md](01-planning.md) | — | M0 Plan signed off |
| 02 | Module: Contracts | [02-module-contracts.md](02-module-contracts.md) | 01 | M1 Contract types on both sides |
| 03 | Module: Model | [03-module-model.md](03-module-model.md) | 02 | |
| 04 | Module: Diagram | [04-module-diagram.md](04-module-diagram.md) | 03 | |
| 05 | Module: Editing | [05-module-editing.md](05-module-editing.md) | 03, 04 | |
| 06 | Module: Engine host | [06-module-engine-host.md](06-module-engine-host.md) | 02–05 | M2 Engine renders and edits fixtures over JSON-RPC |
| 07 | Module: Canvas | [07-module-canvas.md](07-module-canvas.md) | 02 (runs in parallel with 03–06) | |
| 08 | Module: VS Code extension | [08-module-vscode.md](08-module-vscode.md) | 06, 07 | M3 Diagram editor usable in VS Code |
| 09 | Module: Conversion | [09-module-conversion.md](09-module-conversion.md) | 03, 06, 08 | M4 Create .csd, Add to Diagram, Update from code |
| 10 | Module: Export | [10-module-export.md](10-module-export.md) | 02 (module); 06, 08 (wiring) | M5 v1 release candidate |
| 11 | Editing settings from the diagram | [11-diagram-authoring.md](11-diagram-authoring.md) | 10, v0.1.2 | M6 Everyday settings editable from the diagram |
| 12 | Adding, editing and deleting members | [12-adding-members.md](12-adding-members.md) | 11 | M7 Members added and changed from the diagram |
| 13 | Adding and deleting types | [13-adding-types.md](13-adding-types.md) | 12 | M8 A diagram built from an empty file |
| 14 | Renaming types, constructors, association arrows | [14-renaming-and-constructors.md](14-renaming-and-constructors.md) | 13 | M8 (released with 13) |
| 15 | Polish and speed | [15-polish-and-speed.md](15-polish-and-speed.md) | 14 | M9 Fast, smooth editing (v0.4.0) |
| 16 | Auto-arrange and pulling in types | [16-layout-and-growing.md](16-layout-and-growing.md) | 15 | M10 (v0.5.0) |
| 17 | Mermaid export and C# skeletons | [17-export-and-skeletons.md](17-export-and-skeletons.md) | 15 | M11 (v0.6.0) |
| 18 | Public release on the VS Code Marketplace | [18-public-release.md](18-public-release.md) | 15–17 | M12 v1.0.0 on the Marketplace |
| 19 | Visual Studio: the diagram editor | [19-visual-studio-editor.md](19-visual-studio-editor.md) | 18 | M13 Diagram editor usable in Visual Studio 2026 |
| 20 | Visual Studio: commands and public release | [20-visual-studio-commands-and-release.md](20-visual-studio-commands-and-release.md) | 19 | M14 Both extensions published under one version |
| 21 | Polish after the first Visual Studio release | [21-polish.md](21-polish.md) | 20 | M15 Line ends past their box, file icon (v1.2.0) |
| 22 | Templates and qualifiers | [22-templates-and-qualifiers.md](22-templates-and-qualifiers.md) | 21 | M16 Type parameters and qualifiers edited in the diagram (v1.3.0) |
| 23 | Room for qualifiers, new wiki | [23-qualifier-room-and-wiki.md](23-qualifier-room-and-wiki.md) | 22 | M17 Boxes make room for their qualifiers; new wiki (v1.3.1) |
| 99 | Maintenance | [99-maintenance.md](99-maintenance.md) | M5 | |

Order follows dependencies and risk: the contract first (everything depends on it), then the engine pipeline in data-flow order, with the canvas built in parallel against fixtures. Conversion and Export come last because the editor is usable without them. Each of them adds its own Service method, JSON-RPC method and VS Code command on top of phases 06 and 08.

```
01 ─► 02 ─┬─► 03 ─► 04 ─► 05 ─► 06 ─┐
          │                         ├─► 08 ─► 09
          └─► 07 ───────────────────┘     └─► 10
```

Parallel work: phase 07 (TypeScript, `packages/canvas`) touches no files of phases 03–06 (C#, `src/Csd.Core`). Within one phase, run agents in parallel only where tasks touch separate files.

## How a phase is run

- A **module phase** starts with the module outline in its phase doc. The phase's first step (module-phase skill) details the module contract and creates the tasks in [../tasks/](../tasks/README.md); then tasks are implemented one by one.
- Every task is a file `docs/tasks/T-NNNN-*.md`; its status is the source of truth.
- A phase ends when its exit criteria are met and the user has signed it off.

## Risks

| Risk | Impact | Mitigation |
|---|---|---|
| Minimal text rewriting with Roslyn loses formatting or comments | Users stop trusting canvas edits | Spike T-0002: span-based edits kept formatting, comments and line endings in all cases; golden edit tests on fixtures |
| Orthogonal routing quality | Diagrams look bad | Spike T-0003: own grid A* router never crosses boxes; open: crossings and overlapping parallel segments on dense diagrams, tuned in phase 04 behind `IEdgeRouter` |
| Render time on large diagrams | Laggy editing above about 60 boxes | Measured in T-0003: routing 0.1 s at 64 boxes, 0.4 s at 100, 1.2 s at 150. Accepted for v1 (typical diagrams have under 40 boxes); renders are cancellable; later: route caching or a sparse visibility graph |
| C#/TypeScript contract drift | Runtime errors between engine and canvas | Generated types (ADR 0007), spike T-0004; shared fixtures |
| Explorer drops do not reach the webview (spike T-0005) | Adding types by drag and drop is not possible in v1 | *Add to Diagram* command in v1; follow-up spike in phase 08 |
| .NET runtime acquisition fails or is slow | Extension does not start | Spike T-0006: installed runtime used first, download about 9 s once; *Retry* message on failure |
| macOS and Linux untested (runtime acquisition, drops, rendering) | Platform-specific bugs | Accepted for planning; phase 08 tests on at least one other platform before the release candidate |
| Node.js not installed on the dev machine | TypeScript scaffold unverified | Chore T-0007 |
| Text measurement differs between engine and canvas | Text overflows boxes | Monospace font, measured `charWidth` (diagram-contract 8); visual check in 07 |

## Assumptions

- Solo developer with Claude agents; GitHub private repo `CSharpDiagram` (created in T-0001 with the user's go-ahead).
- VS Code ≥ 1.100; Node.js ≥ 22 for development.
- Mermaid export, language server, attribute library, auto-arrange, "pull in" and the Visual Studio extension are after v1.

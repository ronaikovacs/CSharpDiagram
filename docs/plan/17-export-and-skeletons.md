# Phase 17 — Mermaid export and C# skeletons

> Code: `Csd.Core.Export`, `Csd.Core.Conversion`, `Csd.Core.Service`, `packages/vscode` (commands) · Status: **planned** (2026-12-12), tasks are created when the phase starts

## Goal

Get diagrams out of CSD in the two remaining forms the spec names. Both are engine features behind a command, so Visual Studio reuses them.

## Entry criteria

- Phase 16 signed off (or phase 15, if the user moves this phase up: it does not depend on 16).

## Scope

| # | Item | Source |
|---|---|---|
| 1 | **Export as Mermaid**: a `classDiagram` with the types, members and relationships (layout is lost, as Mermaid lays out itself). Written to a `.mmd` file or copied to the clipboard. | app-decisions *Export*, vision ("later") |
| 2 | **Generate C# skeleton**: one compilable `.cs` file per top-level type, in a folder the user picks. | csd-syntax 6.3 (specified, not built) |

## Exit criteria

- Mermaid output renders on GitHub for both examples; generated skeletons of both examples compile.
- Checked by the user; release 0.6.0 with their go-ahead.

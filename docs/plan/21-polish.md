# Phase 21 — Polish after the first Visual Studio release

> Code: `packages/vscode`, `src/Csd.VisualStudio`, docs · Status: **done 2026-12-22 (M15)**; 1.2.0 published for both editors

## Goal

Small improvements for both editors after 1.1.0, plus two larger pieces: line ends that can be dragged past their box, and an options paper for UML templates and qualifiers (built in [phase 22](22-templates-and-qualifiers.md)).

## Entry criteria

- Phase 20 signed off.
- The user has approved the task list.

## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0150](../tasks/T-0150-csd-file-icon.md) | File icon for .csd | — |
| [T-0151](../tasks/T-0151-vs-short-description.md) | Shorten the Visual Studio short description | — |
| [T-0152](../tasks/T-0152-claude-md-visual-studio.md) | CLAUDE.md: mention Visual Studio | — |
| [T-0153](../tasks/T-0153-github-wiki.md) | Move the wiki to GitHub's wiki | — |
| [T-0154](../tasks/T-0154-update-dependencies.md) | Update dependencies | — |
| [T-0155](../tasks/T-0155-remove-wiki-notes.md) | Remove the old wiki files (with the release) | — |
| [T-0156](../tasks/T-0156-drag-end-segment-past-box.md) | Drag an end segment past its box | — |
| [T-0157](../tasks/T-0157-plan-templates-and-qualifiers.md) | Plan templates and qualifiers | — |
| [T-0158](../tasks/T-0158-phase-21-check-and-release.md) | Check and release phase 21 | T-0150..T-0157 |

Agents: as in phase 20 (implementer, a separate reviewer per PR, green CI before merge).

## Exit criteria

- All tasks done.
- The user has checked the icon in both editors.
- With the user's go-ahead: released for both editors under one version.

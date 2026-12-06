---
id: T-0045
type: task
phase: 08-module-vscode
module: vscode
status: review
priority: medium
depends-on: [T-0042]
---

# T-0045: `DiagnosticsPublisher`

## Description

Publish engine diagnostics for every open `csd` text document in a `DiagnosticCollection` (ADR 0008, D-54): render on open and on change (debounced 150 ms), clear on close. Map contract `Range` / severity to VS Code. Works with or without an open diagram.

## Acceptance criteria

- [x] A syntax error in a `.csd` shows in Problems with the right range; fixing it clears it. (Vitest with the real engine; by hand: `docs/reports/img/2026-12-07-t0045-problems.jpg`.)
- [x] Closing the document clears its diagnostics. (Vitest, `ProblemsScheduler.closed`; in VS Code → T-0047.)
- [x] Mapping of ranges and severities tested in Vitest (pure function).

## Notes

- `src/problems.ts` (no `vscode`, D-53): `ProblemsScheduler` (open → render now, change → 150 ms debounce, older results dropped, close clears) and `problemSeverity`. `src/diagnostics.ts`: the `DiagnosticCollection` adapter. `LOOKUP_METRICS` moved here from `diagramEditor.ts`.
- Documents are picked by `.csd` extension (D-61), not language id. Restart Engine and runtime Retry also refresh the problems.
- D-65: activation also on `workspaceContains:**/*.csd`, so problems appear for `.csd` files opened as text when `*.csd` is mapped to another language.
- Seen by hand: with `files.associations *.csd → csharp` the C# extension adds its own copy of syntax errors (no `csd` source). That is the user setting, not ours.

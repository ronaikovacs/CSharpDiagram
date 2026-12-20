---
id: T-0133
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: todo
priority: high
depends-on: [T-0131]
---

# T-0133: DiagramSession in C#

## Description

The Mediator between one canvas and the engine for one document (diagram-contract 2.1–2.3), ported from `packages/vscode/src/diagramSession.ts`. The document, engine and canvas come in as interfaces, so it is tested without Visual Studio.

## Acceptance criteria

- [ ] The cases of `diagramSession.test.ts` pass in C#: debounce, stale results dropped, rejected and stale edits, empty edits resend, renamed and added ids, theme before the first model.
- [ ] Models are passed to the canvas as the engine's raw JSON.

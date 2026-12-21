---
id: T-0133
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: review
priority: high
depends-on: [T-0131]
---

# T-0133: DiagramSession in C#

## Description

The Mediator between one canvas and the engine for one document (diagram-contract 2.1–2.3), ported from `packages/vscode/src/diagramSession.ts`. The document, engine and canvas come in as interfaces, so it is tested without Visual Studio.

## Acceptance criteria

- [x] The cases of `diagramSession.test.ts` pass in C#: debounce, stale results dropped, rejected and stale edits, empty edits resend, renamed and added ids, theme before the first model.
- [x] Models are passed to the canvas as the engine's raw JSON.

## Result

- `src/Csd.VisualStudio/Session/`: `DiagramSession` and its ports `ISessionDocument`, `ISessionEngine`, `ISessionHost`, plus `EngineCallException` for engine error codes. No Visual Studio types, so the test project compiles the sources directly.
- The engine's render result stays a `JsonElement`; the `model` message is written from its raw text, so numbers reach the canvas exactly as the engine wrote them (test `Model_numbers_pass_through_unchanged`).
- `DiagramSessionTests`: all cases of `diagramSession.test.ts`, plus raw-number pass-through, logging of non-engine edit failures, dispose during a render or debounce, and pull-in without references (26 tests).
- The debounced render runs through `ISessionHost.Run`, so the editor can start it on the JoinableTaskFactory (T-0134).

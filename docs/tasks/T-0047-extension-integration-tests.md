---
id: T-0047
type: task
phase: 08-module-vscode
module: vscode
status: review
priority: high
depends-on: [T-0044, T-0045]
---

# T-0047: `@vscode/test-electron` integration tests

## Description

A few end-to-end tests in `packages/vscode/test` (conventions: testing table): open `AbstractFactory.csd` with `csd.diagram`, apply an edit through the session (the test sends the canvas message), check the text, undo, check the text again; a broken `.csd` publishes diagnostics; killing the engine recovers on the next edit. Run with `npm run test:e2e -w csd-vscode`; CI runs it on Linux with xvfb if it stays under 3 minutes, otherwise locally only (recorded here).

## Acceptance criteria

- [x] The tests pass locally on Windows (6 passing, 52 s with the VS Code download).
- [x] CI decision recorded: runs in CI, own job "Extension integration tests" on Linux with `xvfb-run` (57 s) (D-67).
- [~] From T-0044 (D-64): theme message and Go to Code selection are tested. CSP violations cannot be read from an extension test (the webview console is not reachable); evidence instead: the canvas draws in the hand check and the `model` reaches it, so script and styles load under the CSP.

## Notes

- `test/e2e/`: `runTests.ts` (downloads VS Code into `.vscode-test`, installs the .NET Install Tool, copies the fixture and a broken copy into a temp workspace), `suite.ts` (Mocha without globals), `extension.e2e.ts` (6 cases).
- D-66: `activate` returns a test API only when `extensionMode === Test`: `sessions(uri)`, `sent(uri)` (messages to the canvas, recorded only in test mode), `engineProcessId()`. The tests send canvas messages to the session as the webview would; no mouse.
- Covered: default editor is the diagram (`vscode.open`, T-0046), drag + one undo, theme, Go to Code, Problems error + fix, killed engine recovers on the next edit.
- Not covered: closing a document clears problems (VS Code fires the close event late; covered in Vitest).

---
id: T-0047
type: task
phase: 08-module-vscode
module: vscode
status: todo
priority: high
depends-on: [T-0044, T-0045]
---

# T-0047: `@vscode/test-electron` integration tests

## Description

A few end-to-end tests in `packages/vscode/test` (conventions: testing table): open `AbstractFactory.csd` with `csd.diagram`, apply an edit through the session (the test sends the canvas message), check the text, undo, check the text again; a broken `.csd` publishes diagnostics; killing the engine recovers on the next edit. Run with `npm run test:e2e -w csd-vscode`; CI runs it on Linux with xvfb if it stays under 3 minutes, otherwise locally only (recorded here).

## Acceptance criteria

- [ ] The tests pass locally on Windows.
- [ ] CI decision recorded (runs in CI, or why not).
- [ ] From T-0044 (D-64): a theme change reaches the webview; `openAsCode` with a range selects it; the webview loads with no CSP violation.

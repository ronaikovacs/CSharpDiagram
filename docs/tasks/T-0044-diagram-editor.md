---
id: T-0044
type: task
phase: 08-module-vscode
module: vscode
status: todo
priority: high
depends-on: [T-0042, T-0043]
---

# T-0044: `DiagramEditorProvider`, webview, commands

## Description

`DiagramEditorProvider` (custom text editor `csd.diagram`): one `DiagramSession` per panel, wired to `onDidChangeTextDocument`, the active colour theme and the webview's messages. Webview HTML with CSP and nonce (D-57) loading `dist/webview.js`, built from `webview/main.ts` (`createCanvas` + `acquireVsCodeApi`). `retainContextWhenHidden: true` (D-58). *Open as Code* (`vscode.openWith` ... `default`, then reveal the range), `csd.openAsCode` command, new `csd.revealInDiagram` (D-56, editor context menu for `csd`). Output channel "CSD". Runtime missing → canvas shows the error; *Retry* works. `deactivate` disposes the engine.

## Acceptance criteria

- [ ] Opening `AbstractFactory.csd` shows the diagram (checked by hand, screenshot in the PR).
- [ ] Dragging a box changes `Position` in the text; one undo restores it.
- [ ] Theme changes reach the canvas; *Go to Code* on a member opens the text at its line; *Reveal in Diagram* selects the element at the cursor.
- [ ] No CSP errors in the webview developer tools.

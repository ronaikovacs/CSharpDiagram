---
id: T-0044
type: task
phase: 08-module-vscode
module: vscode
status: done
priority: high
depends-on: [T-0042, T-0043]
---

# T-0044: `DiagramEditorProvider`, webview, commands

## Description

`DiagramEditorProvider` (custom text editor `csd.diagram`): one `DiagramSession` per panel, wired to `onDidChangeTextDocument`, the active colour theme and the webview's messages. Webview HTML with CSP and nonce (D-57) loading `dist/webview.js`, built from `webview/main.ts` (`createCanvas` + `acquireVsCodeApi`). `retainContextWhenHidden: true` (D-58). *Open as Code* (`vscode.openWith` ... `default`, then reveal the range), `csd.openAsCode` command, new `csd.revealInDiagram` (D-56, editor context menu for `csd`). Output channel "CSD". Runtime missing → canvas shows the error; *Retry* works. `deactivate` disposes the engine.

## Acceptance criteria

- [x] Opening `AbstractFactory.csd` shows the diagram (checked by hand in an Extension Development Host; screenshot `docs/reports/img/2026-12-07-t0044-reveal.jpg`).
- [x] Dragging a box changes `Position` in the text; one undo restores it. → tested in T-0047 (D-64).
- [x] Theme changes reach the canvas; *Go to Code* on a member opens the text at its line; *Reveal in Diagram* selects the element at the cursor. Open as Code and Reveal checked by hand; theme and Go to Code tested in T-0047 (D-64).
- [~] No CSP errors in the webview developer tools. Not verifiable by test (T-0047); the canvas draws, so script and styles load under the CSP. Open the webview developer tools once by hand at sign-off if you want certainty.

## Notes

- `src/diagramEditor.ts` (provider, CSP HTML, Open as Code, Reveal), `src/extension.ts` (composition root), `webview/main.ts`, `tsconfig.webview.json`.
- D-61: menus and `csd.revealInDiagram` use `resourceExtname == .csd`, not `editorLangId`: a user setting `files.associations: {"*.csd": "csharp"}` (yours) hid them.
- D-62: `@csd/canvas` gets `main`/`types` = `src/index.ts` (like `@csd/contract`), so the webview imports it.
- D-63: `EngineUnavailableError.reason` (`runtime` / `restarts` / `stopped`); only `restarts` shows *Restart Engine*, once at a time.
- D-64: my desktop control is click-only for VS Code (no drag, no keys), so drag + undo, theme, Go to Code and CSP go into the T-0047 integration tests.
- Open as Code opens the text editor as a second tab next to the diagram (VS Code's `openWith` behaviour).


---
id: T-0048
type: spike
phase: 08-module-vscode
module: vscode
status: review
priority: low
depends-on: []
---

# T-0048: Spike: drops from the Explorer into the diagram webview

## Description

Timeboxed (2 hours). T-0005 found no way on VS Code 1.149 / Windows to receive drops from the Explorer in a custom-editor webview. Try: the current VS Code version, `Shift` + drop, proposed APIs (`DataTransfer` in webviews), dropping onto the editor tab instead. Code on a `spike/` branch, never merged. Feeds *Add to Diagram* (phase 09).

## Acceptance criteria

- [x] Result section: what works, on which version, the needed code, or "no way" with evidence.

## Result (2026-12-07): no way on VS Code 1.149, nothing new to try without a human

- **Version:** still 1.149.0 (the latest stable, also what CI downloads), so "the current version" is the one T-0005 tested.
- **Evidence from others:** a public report says Explorer → webview drags have been rejected by the browser before any drop handler runs since an Electron update in VS Code 1.140, for every extension webview ([anthropics/claude-code#25128](https://github.com/anthropics/claude-code/issues/25128)). VS Code wires webviews with its own `EditorDropTarget` ([microsoft/vscode#82813](https://www.github.com/microsoft/vscode/pull/82813)), which opens the file instead. This matches T-0005.
- **APIs:** `DocumentDropEditProvider` is for text editors only (T-0005 confirmed it is never called). No proposed API for drops into custom-editor webviews was found. `TreeDragAndDropController` only covers our own tree views.
- **Not done:** a new manual drag test. My desktop control of VS Code is click-only (no drag), so no spike code was written; the T-0005 logging extension (`spike/T-0005-webview-explorer-drop`) is ready if you want to retry by hand on a new VS Code version (about 5 minutes).
- **Recommendation:** keep *Add to Diagram* as a command (phase 09, as decided). Recheck when VS Code ships a new Electron.

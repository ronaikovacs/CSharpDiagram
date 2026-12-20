# ADR 0011: Visual Studio host: in-process VSSDK editor with WebView2

- **Status:** Accepted (spikes T-0128 to T-0130, 2026-12-20; keyboard and themes are checked by hand in phase 19)
- **Date:** 2026-12-20

## Context

CSD gets a second host, for Visual Studio 2026 (user decision, 2026-12-20; Visual Studio 2022 is not supported). It must reuse the engine and the canvas unchanged (ADR 0001) and show a `.csd` as a diagram on top of the normal text document.

Visual Studio has two extension models. Microsoft's current comparison lists *custom editors (designer surfaces)* as not supported by the newer, out-of-process VisualStudio.Extensibility model; they need VSSDK, alone or as a hybrid.

## Options

1. **In-process VSSDK extension** (C#, .NET Framework 4.8), canvas in WebView2, engine as a separate process.
2. **Hybrid:** VisualStudio.Extensibility for commands, VSSDK for the editor. Two models in one package, still in-process and on .NET Framework.
3. **Out-of-process with a tool window** instead of an editor. Modern .NET, but no diagram as the document's editor, so undo, save and dirty state would not be the editor's own.

## Decision

Option 1, in a new project `src/Csd.VisualStudio`.

- **Editor:** an editor factory for `.csd`. The diagram is the default view; the code view is Visual Studio's text editor. Both work on the same text buffer, so undo, save and dirty state are Visual Studio's own.
- **Session logic is written again in C#.** `DiagramSession` (about 280 lines of TypeScript) runs in the VS Code extension host, which Visual Studio does not have. The C# version follows diagram-contract 2.1 to 2.3 and is tested with the same cases as `diagramSession.test.ts`.
- **Canvas:** the same canvas, with a small entry file for WebView2 messaging and a mapping of Visual Studio theme colours to the variables the canvas uses (`--vscode-*`).
- **Contract types:** the `Csd.Core.Contracts` sources are compiled into the host (T-0128). Models go to the canvas as the engine's raw JSON, because .NET Framework writes doubles with other last digits.
- **Libraries:** `StreamJsonRpc`, `System.Text.Json` and WebView2 come from Visual Studio; none of them is in the VSIX (T-0128, T-0130).
- **Code view colouring:** open; the TextMate grammar did not colour our buffer in the spike (T-0129).
- **Own solution:** `Csd.VisualStudio.slnx`, built on Windows only, so `Csd.slnx` keeps building on Linux.

## Consequences

- The host runs inside Visual Studio: a bug there can hang or crash it. The host stays thin; parsing and layout stay in the engine process.
- Host behaviour exists twice. A change to the session rules needs both hosts changed, and shared test cases guard against drift.
- CI gets a Windows job.
- If Microsoft adds custom editors to VisualStudio.Extensibility, this can be revisited; the engine and canvas would not change.

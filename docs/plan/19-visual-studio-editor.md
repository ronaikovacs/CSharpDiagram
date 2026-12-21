# Phase 19 — Visual Studio: the diagram editor

> Code: `src/Csd.VisualStudio` (new), a WebView2 entry for the canvas, CI · Status: **signed off 2026-12-21 (M13)**; all tasks done, including the Roslyn colouring (ADR 0014, T-0139, T-0140)

## Goal

Open and edit a `.csd` as a diagram in Visual Studio 2026, as well as in VS Code. The result is a VSIX the user installs locally; nothing is published in this phase.

## Entry criteria

- Phase 18 signed off.
- This plan and [ADR 0011](../adr/0011-visual-studio-host.md) approved.

## Decisions by the user (2026-12-20)

| Question | Answer |
|---|---|
| Visual Studio versions | **2026 only** |
| First public release | **Everything, in two steps**: the editor (this phase), then commands and publishing ([phase 20](20-visual-studio-commands-and-release.md)) |
| .NET 10 missing | **Find it, else link to the download** ([ADR 0012](../adr/0012-dotnet-runtime-in-visual-studio.md)) |
| Versions | **One shared version** with VS Code ([ADR 0013](../adr/0013-one-version-for-both-extensions.md)) |

## Module outline: Visual Studio host

| | |
|---|---|
| **Purpose** | Host the canvas and the engine in Visual Studio; own the document. |
| **Must not** | Parse or lay out `.csd`, load `Csd.Core` or Roslyn into Visual Studio, change the canvas's behaviour, download anything. |
| **Depends on** | The engine process (diagram-contract 6), the canvas bundle (diagram-contract 7). |
| **Owns** | The text buffer link, engine process lifetime, editor registration, settings page. |
| **Key parts** | `CsdPackage`, `DiagramEditorFactory`, `DiagramPane` (WebView2), `DiagramSession`, `EngineClient`, `RuntimeLocator` |
| **Patterns** | Mediator (`DiagramSession`, as in VS Code); Adapter (text buffer and WebView2 behind small interfaces, so the session is testable without Visual Studio) |

## Scope

1. Spikes first (below); each can change ADR 0011.
2. `.csd` opens as a diagram. *View Code* and *Open as Code* open the text editor on the same buffer; *View Designer* goes back.
3. Every canvas edit works, each as one undo step. Undo, redo, save, dirty mark and outside file changes are Visual Studio's own.
4. Engine process: started on first use, restarted after a crash, ended with Visual Studio. Its log goes to a *CSD* pane in the Output window.
5. Theme: light, dark and high contrast, following a change at once.
6. Code view: C# colouring for `.csd`; engine problems in the Error List, where a double-click goes to the line.
7. Settings in *Tools → Options*: the same ones as `csd.*` in VS Code.
8. CI builds and tests the extension on Windows.

**Not in this phase:** Solution Explorer commands, exports and publishing (phase 20). Visual Studio 2022, a language server and the live Roslyn workspace are out of scope for both phases.

## Tasks

| Task | What | Depends on |
|---|---|---|
| [T-0128](../tasks/T-0128-spike-vs-project-and-build.md) | Spike: project, contract types on .NET Framework, build in CI | — |
| [T-0129](../tasks/T-0129-spike-vs-diagram-editor.md) | Spike: canvas in an editor window on a shared text buffer | T-0128 |
| [T-0130](../tasks/T-0130-spike-vs-engine-and-runtime.md) | Spike: find .NET 10, start the engine, render | T-0128 |
| [T-0131](../tasks/T-0131-vs-project.md) | Project, packaging and Windows CI | — |
| [T-0132](../tasks/T-0132-vs-engine-client.md) | Engine client, .NET lookup and the CSD output pane | T-0131 |
| [T-0133](../tasks/T-0133-vs-diagram-session.md) | DiagramSession in C# | T-0131 |
| [T-0134](../tasks/T-0134-vs-diagram-editor.md) | Diagram editor: factory, WebView2 pane, buffer edits | T-0132, T-0133 |
| [T-0135](../tasks/T-0135-vs-keyboard-theme.md) | Keyboard and theme in the diagram | T-0134 |
| [T-0136](../tasks/T-0136-vs-code-view.md) | Code view colouring and Error List | T-0134 |
| [T-0137](../tasks/T-0137-vs-settings.md) | Settings in Tools → Options | T-0134 |
| [T-0138](../tasks/T-0138-vs-phase-19-check.md) | Check the local VSIX (user) | T-0135, T-0136, T-0137 |
| [T-0139](../tasks/T-0139-spike-roslyn-colouring.md) | Spike: code view colouring with Roslyn (ADR 0014) | T-0136 |
| [T-0140](../tasks/T-0140-vs-roslyn-colouring.md) | Code view colouring with Roslyn | T-0139 |

## Contract (detailed 2026-12-20, after the spikes)

No engine, contract or canvas change. The host speaks diagram-contract 6 to the engine and 7 to the canvas, as VS Code does.

| Part | Responsibility | Tested by |
|---|---|---|
| `CsdPackage` | Registration (editor factory, options page, output pane); owns one `EngineClient` | scripted check |
| `RuntimeLocator` | ADR 0012 lookup; `null` means the download message | unit tests |
| `EngineClient` | Process, `initialize`, requests, restart limit (D-55), shutdown | unit tests with the real engine |
| `DiagramSession` | Mediator per open diagram (diagram-contract 2.1–2.3); `ISessionDocument`, `ISessionEngine`, `ISessionCanvas` ports | unit tests (cases of `diagramSession.test.ts`) |
| `DiagramEditorFactory`, `DiagramPane` | Views on one `VsTextBuffer`; WebView2; Adapters to the session's ports | scripted check, user check |
| `CsdClassifier`, Error List sink | Colouring (P-1: own classifier) and diagnostics, T-0136 | unit tests |
| Options page, Output pane | Adapters for settings (T-0137) and the engine log (T-0132) | unit tests |
| `Canvas/index.html` | WebView2 entry page (T-0131); colour mapping in T-0135 | packaging test, screenshots |

Patterns: Mediator (`DiagramSession`), Adapter (buffer, WebView2, options behind the ports), Facade (`EngineClient`).

## Risks

| Risk | Mitigation |
|---|---|
| Visual Studio shortcuts take keys from the canvas (Delete, Ctrl+Z, Ctrl+A, Escape), or the reverse | Checked in T-0129 before anything is built on it |
| Diagram and code view open together on one buffer | T-0129; if Visual Studio resists, only one view at a time (as in VS Code) |
| Library conflicts inside Visual Studio (`System.Text.Json`, `StreamJsonRpc`, WebView2) | T-0128 and T-0130 try the versions Visual Studio ships first |
| Visual Studio UI is hard to test automatically | Logic behind interfaces with unit tests; a short hands-on checklist for the user |
| The new `Microsoft.VisualStudio.Sdk.Build` project SDK documents Visual Studio 18.11 or later; 18.13 is installed | T-0128 tries it; fallback `Microsoft.NET.Sdk` with `Microsoft.VSSDK.BuildTools`, or the user updates Visual Studio |

## Agents and handoffs

Architect (spikes, contract) → implementer → tester → reviewer (a separate agent). Handoffs through the task files. T-0129 and T-0130 may run in parallel after T-0128. **Final say:** the user. Stop and ask when a spike contradicts ADR 0011 or the contract would change.

## Exit criteria

- Both examples open, edit, undo, save and reopen correctly in Visual Studio 2026.
- CI is green on all jobs, including the new Windows job; VS Code behaviour is unchanged.
- The user has checked the local VSIX.

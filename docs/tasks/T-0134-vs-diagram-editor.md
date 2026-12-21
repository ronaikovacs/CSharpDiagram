---
id: T-0134
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: review
priority: high
depends-on: [T-0132, T-0133]
---

# T-0134: Diagram editor: factory, WebView2 pane, buffer edits

## Description

The editor factory (diagram as primary and designer view, code window as *Code* view on the same buffer), the WebView2 pane with the canvas served from the extension folder, and edits applied to the buffer as one undo step (findings of T-0129).

## Acceptance criteria

- [ ] A `.csd` opens as a diagram from *Open File* and from Solution Explorer; *Open With…* offers the code editor.
- [ ] Every canvas edit is one undo step; undo, redo, dirty mark and save are Visual Studio's own; outside changes to the file re-render.
- [ ] *Open as Code* on the canvas and *View Code* open the code window and select the range; *View Designer* goes back.
- [ ] With no runtime found, the editor shows *Download .NET 10* (opens the download page) and *Retry* (from T-0132); the engine log shows in the *CSD* Output pane.
- [x] A scripted check, written here (the spike's was thrown away), runs locally in the experimental instance; how to run it is in `src/Csd.VisualStudio/README.md` (Visual Studio is not on CI runners).

## Result

- `DiagramEditorFactory` (`.csd` → diagram as primary and designer view, code window as *Code* view, one `VsTextBuffer`) and `DiagramPane` (WebView2 with the canvas from the extension folder; Adapters from the buffer, engine and page to `DiagramSession`). Each canvas edit is one `ITextEdit`, so one undo step, with Visual Studio's own undo, dirty mark and save; buffer changes re-render.
- *Open as Code* opens the code view and selects the range. Export and Pull in log "phase 20".
- No runtime: an info bar with *Download .NET 10* (opens the download page) and *Retry*. The *CSD* Output pane logs the engine and "first model shown".
- The VSIX ships no WebView2 files (the loader too is Visual Studio's); the packaging test checks it.
- `check-in-vs.ps1` (see `README.md`), run locally in Visual Studio 18.13: the diagram opened from a file showed its first model (12 boxes) 4 s after start, and the engine ended with Visual Studio.

**Not checked here (left for the user's check, T-0138):** opening from Solution Explorer, *Open With…*, edits with undo / redo / save in the real editor (the mechanism was proven in T-0129), *View Code* / *View Designer*, outside file changes, the info bar (Visual Studio's own .NET copy is always found on this machine). The screen was locked, so no screenshot.

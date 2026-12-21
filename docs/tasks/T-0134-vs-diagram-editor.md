---
id: T-0134
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: todo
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
- [ ] A scripted check, written here (the spike's was thrown away), runs locally in the experimental instance; how to run it is in `src/Csd.VisualStudio/README.md` (Visual Studio is not on CI runners).

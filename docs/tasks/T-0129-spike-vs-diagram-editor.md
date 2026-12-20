---
id: T-0129
type: spike
phase: 19-visual-studio-editor
module: visualstudio
status: todo
priority: high
depends-on: [T-0128]
---

# T-0129: Spike: the canvas in a Visual Studio editor window

## Description

Question: can the canvas run as the default editor for `.csd` on the same text buffer as the code view, with Visual Studio's own undo and save? A recorded model is enough; no engine is needed.

Throwaway code on a `spike/` branch; it is not merged.

## Acceptance criteria

- [ ] A `.csd` from a project and from *Open File* opens in an editor window that shows the canvas in WebView2.
- [ ] A canvas message changes the text buffer as one undo step; Ctrl+Z in the diagram undoes it, and the dirty mark and save work.
- [ ] *View Code* opens the text of the same buffer; typing there reaches the diagram window. It is known whether both can stay open together.
- [ ] Delete, Escape, Ctrl+A, Ctrl+Z / Ctrl+Y, Ctrl+S and text fields in the canvas work.
- [ ] Theme colours reach the canvas in light, dark and high contrast.
- [ ] C# colouring in the code view: the existing TextMate grammar is tried.

## Notes

- WebView2 libraries: try the version Visual Studio ships (found in `Common7\IDE\PrivateAssemblies`) before adding our own.

## Result

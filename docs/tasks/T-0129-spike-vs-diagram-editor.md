---
id: T-0129
type: spike
phase: 19-visual-studio-editor
module: visualstudio
status: review
priority: high
depends-on: [T-0128]
---

# T-0129: Spike: the canvas in a Visual Studio editor window

## Description

Question: can the canvas run as the default editor for `.csd` on the same text buffer as the code view, with Visual Studio's own undo and save? A recorded model is enough; no engine is needed.

Throwaway code on a `spike/` branch; it is not merged.

## Acceptance criteria

- [ ] A `.csd` from a project and from *Open File* opens in an editor window that shows the canvas in WebView2.
- [x] A canvas message changes the text buffer as one undo step; Ctrl+Z in the diagram undoes it, and the dirty mark and save work.
- [x] *View Code* opens the text of the same buffer; typing there reaches the diagram window. It is known whether both can stay open together.
- [ ] Delete, Escape, Ctrl+A, Ctrl+Z / Ctrl+Y, Ctrl+S and text fields in the canvas work.
- [ ] Theme colours reach the canvas in light, dark and high contrast.
- [x] C# colouring in the code view: the existing TextMate grammar is tried.

## Notes

- WebView2 libraries: try the version Visual Studio ships (found in `Common7\IDE\PrivateAssemblies`) before adding our own.

## Result

**Yes: the canvas runs as the `.csd` editor on Visual Studio's own text buffer, with its undo and save.** Checked with a scripted run inside Visual Studio 18.13 (experimental instance), using the real engine.

- **Editor:** an editor factory for `.csd` (primary and designer view: the canvas in WebView2; *Code* view: Visual Studio's code window). Both views share one `VsTextBuffer` and stay open together; typing in the code view re-renders the diagram (about 0.2 s).
- **Edits:** a canvas `edit` → engine → one `ITextEdit` on the buffer → one undo step. One undo restores the text and clears the dirty mark; redo works. Further undos never remove the loaded text. Save through the running document table writes the buffer.
- **Undo needs** `ITextBufferUndoManagerProvider.GetTextBufferUndoManager(buffer)` before the first edit, or the diagram's edits are not recorded. `ITextUndoHistory.CanUndo` is always true there; the host must not loop on it.
- **WebView2:** the copy Visual Studio ships (1.0.3967) is used; compiled against 1.0.2903, nothing in the VSIX. The canvas is served from the extension folder through a virtual host name; `acquireVsCodeApi` and `message` events are mapped onto `chrome.webview` by a few lines in the page, so `@csd/canvas` is unchanged.
- **Theme:** only the background and the light / dark kind reach the canvas, in the current (dark) theme. Switching themes, light and high contrast were not checked; the full colour mapping is build work (T-0135).
- **Colouring:** not working. With our grammar registered and the TextMate service set as language service, the buffer stays `plaintext` and gets no classifications. Visual Studio ships the C# grammar only inside other features (Razor, in their own folders). Not tried: a grammar without `source.cs`, or a MEF classifier. → parked as **P-1** in the night report (needs the user, since ADR 0008 names the TextMate grammar).
- **Not checked (hands-on, for the user's check):** real keyboard input — Delete, Escape, Ctrl+A, Ctrl+Z / Ctrl+Y and Ctrl+S with focus in the canvas, and typing in canvas text fields. Opening from a project in Solution Explorer was not checked; only *Open File* (devenv with a file) was.
- First model 2.4 s after the editor opened (stopwatch in the scripted log), including the cold engine start.

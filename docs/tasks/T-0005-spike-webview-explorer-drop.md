---
id: T-0005
type: spike
phase: 01-planning
module: none
status: done
priority: medium
depends-on: [T-0007]
---

# T-0005: Drop from the Explorer into a custom-editor webview

## Description

Verify how files dragged from the VS Code Explorer reach a custom text editor's webview: with and without Shift, which data is available (`text/uri-list`, `resourceurls`), drop position, behaviour on Windows/macOS. Also check an alternative: `DocumentDropEditProvider` does not apply to custom editors — confirm.

## Acceptance criteria

- [x] Minimal extension prototype receiving a drop with file URIs and the drop point.
- [x] Result section: exact behaviour, required code, UX hint for users (e.g. "hold Shift to drop").
- [x] app-decisions *Add to diagram* row confirmed or corrected.

## Notes

## Result

Done on 2026-12-05, on VS Code 1.149.0 and Windows 11. Code is on branch `spike/T-0005-webview-explorer-drop` (`spikes/T-0005`, never merged):

- `ext/`: a minimal extension with a custom text editor for `*.t5drop`. Its webview logs `dragenter`/`drop` with the data types, the data, the files, the drop point and the modifier keys.
- It also registers a `DocumentDropEditProvider` for the same language.
- The events were written to `drop-log.jsonl`. The log of the manual run is kept as `drop-log.evidence.jsonl`.

The user did the drags by hand, because desktop control of VS Code does not allow dragging.

| Drag | What happened | Webview events |
|---|---|---|
| VS Code Explorer → diagram, no Shift (file) | VS Code opened the file | none |
| VS Code Explorer → diagram, Shift (file, folder, two files) | **Nothing**: no drop indicator, nothing opened | **none, not even `dragenter`** |
| Windows File Explorer → diagram, no Shift | VS Code opened the file | `dragenter` only (types `["Files"]`) |
| Windows File Explorer → diagram, Shift | Dropped into the webview | `drop` at x 394, y 726 (webview coordinates), `shiftKey: true`, types `["Files"]` |

**What arrives in a drop from the OS:**

- Only the `Files` type: a `File` with name, size and readable contents (`File.text()`).
- **No path.** `File.path` is not available in the sandboxed webview.
- No `text/uri-list` and no `resourceurls`.
- A folder would arrive as an entry without contents.

**`DocumentDropEditProvider`:** it was registered but never called, which confirms it applies to text editors only.

**Conclusions:**

- **Drops from VS Code's Explorer do not reach a custom editor's webview** on this version and platform, with or without Shift. The assumption in app-decisions, that Shift makes it work, is wrong.
- **Drops from the OS file manager with Shift work,** but give file contents only: no path, no folders.
- **Also confirmed:** a file passed on the command line opens as text, not in the default custom editor. This was already seen in T-0007 and is noted for phase 08.
- **Not tested:** macOS and Linux, and other VS Code versions.

**Decision (user, 2026-12-05):**

- **v1:** *Add to Diagram* is a **command** on `.cs` files and folders in the Explorer context menu. It accepts multiple selected files and folders and adds to the active `.csd`. The added types get no `Position`, so the v1 grid placement puts them in the free area (T-0003).
- **No drop support in v1.** The drop path, including the OS Shift-drop, is postponed.
- **A follow-up spike in phase 08** looks again for a way to make Explorer drops work. Candidates: other VS Code versions and platforms, a `TreeDragAndDropController` (only works for our own tree views), proposed APIs, and the OS Shift-drop with file contents.

**Required code for the command (phase 09):**

- `menus.explorer/context` with `when: resourceExtname == .cs || explorerResourceIsFolder`.
- The handler signature `(uri: Uri, uris: Uri[])` covers multi-select.
- Find the target diagram from the active custom editor tab (`vscode.window.tabGroups.activeTabGroup.activeTab.input` of type `TabInputCustom` with `viewType` `csd.diagram`). If there is none, ask with a quick pick of open `.csd` files.

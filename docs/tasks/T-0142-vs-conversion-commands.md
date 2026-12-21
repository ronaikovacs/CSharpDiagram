---
id: T-0142
type: task
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: done
priority: high
depends-on: [T-0141]
---

# T-0142: Create .csd, Add to Diagram, Update from Code, Add Referenced Type

## Description

Port `conversion.ts` (pure helpers, with its tests) and `conversionCommands.ts` to the Visual Studio host. Solution Explorer passes its selection (files, folders, projects); results are new files (added to the project where needed) or edits to the open diagram's buffer (one undo step). The canvas's *Add Referenced Type…* uses the same path.

## Acceptance criteria

- [x] Same behaviour as VS Code for the four commands, including the file limit, skipped folders and the overwrite question.
- [x] Unit tests: the same cases as `conversion.test.ts`.
- [x] A new `.csd` appears in an older (non-SDK) project too.

## Notes (2026-12-21)

- `Commands/Conversion.cs`: port of `conversion.ts`, with the same test cases, plus the file search (D-70) and engine paths relative to the solution folder.
- `Commands/ConversionCommands.cs`: the four flows behind two ports (`IConversionEngine`, `IConversionUi`), tested with fakes.
- `Commands/VsConversionUi.cs`: the Visual Studio side.
  - Open documents and their unsaved text come from the running document table.
  - Edits go to the document's text buffer as one undo step, with a version check.
  - It uses the save dialog, a small pick dialog (`PickDialog`), status-bar progress and message boxes.
- Differences from VS Code:
  - A project node counts as its folder, and a new .csd from a project is saved inside the project folder.
  - Sources are looked for in the solution's folder (VS Code: the workspace folder).
  - Notes and warnings are message boxes (VS Code: notifications).
- The canvas's *Add Referenced Type…* now works through the same path.
- Not checked in Visual Studio yet: the older (non-SDK) project case (`IVsProject.AddItem`, criterion 3) is open until the user's check.
- After review:
  - A new file is added to an older project only when it is inside the project folder, and a failed add is reported.
  - Links and junctions are not followed.
  - Unreadable files are left out with a warning.
  - A failed buffer edit says so, instead of "the diagram changed".
  - Engine errors point to Restart Engine or the .NET download.
  - The pick dialog uses Visual Studio's theme, gets focus, and ticks with Space.
- Checked by the user on 2026-12-21 (SDK-style and older project): all four commands work.

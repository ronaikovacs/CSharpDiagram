---
id: T-0142
type: task
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: todo
priority: high
depends-on: [T-0141]
---

# T-0142: Create .csd, Add to Diagram, Update from Code, Add Referenced Type

## Description

Port `conversion.ts` (pure helpers, with its tests) and `conversionCommands.ts` to the Visual Studio host. Solution Explorer passes its selection (files, folders, projects); results are new files (added to the project where needed) or edits to the open diagram's buffer (one undo step). The canvas's *Add Referenced Type…* uses the same path.

## Acceptance criteria

- [ ] Same behaviour as VS Code for the four commands, including the file limit, skipped folders and the overwrite question.
- [ ] Unit tests: the same cases as `conversion.test.ts`.
- [ ] A new `.csd` appears in an older (non-SDK) project too.

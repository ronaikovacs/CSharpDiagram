---
id: T-0117
type: task
phase: 17-export-and-skeletons
module: vscode
status: review
priority: high
depends-on: [T-0116]
---

# T-0117: Host: *Generate C# Skeleton…*

## Description

A command *Generate C# Skeleton…* (editor title of a diagram, Command Palette, Explorer menu on a `.csd`) asks for a folder (default: the `.csd`'s folder), calls `csd/skeleton`, asks once before overwriting files (D-201) and writes the files as one workspace edit.

## Acceptance criteria

- [x] Command and menus; errors in the `.csd` shown in Problems and a message, nothing written (D-199).
- [x] Overwrite question with the count; *Cancel* writes nothing.
- [x] Wiki (*Code and diagrams*) updated; tests for the parts without `vscode`.

## Notes

- `csd.generateSkeleton` in `conversionCommands.ts`: engine `csd/skeleton`, folder dialog (default: the `.csd`'s folder), one modal question when files exist (`overwriteQuestion`, D-201), then one `WorkspaceEdit` of `createFile(…, { overwrite, contents })`. Tests pass the folder and `true` to skip the dialogs.
- With errors the engine returns no files; the host says how many errors and points to Problems (they are there already while the diagram is open).
- Menus: editor title overflow, Command Palette, Explorer on `.csd`.
- Review: one blocker, fixed: the Explorer passes its selection as the second argument, which was taken as the target folder; only a `Uri` is now. Also fixed: default folder for remote `.csd`s, a host check that paths stay inside the folder (`safePath`), no Explorer entry for multi-select, "no types" as information. Left: no undo (Explorer Undo does not cover extension edits; found in T-0118, the wiki says so); no "Show Problems" button.

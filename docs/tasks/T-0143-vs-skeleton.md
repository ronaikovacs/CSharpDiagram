---
id: T-0143
type: task
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: review
priority: medium
depends-on: [T-0142]
---

# T-0143: Generate C# Skeleton

## Description

Port *Generate C# Skeleton…*: folder dialog, overwrite question, files added to the project where needed.

## Acceptance criteria

- [x] Same files as VS Code for the example.
- [x] The overwrite question appears when files exist.

## Notes (2026-12-21)

- `ConversionCommands.GenerateSkeletonAsync`: port of VS Code's `generateSkeleton`. The engine call is the same `csd/skeleton`, so the files are the same as VS Code's. It is tested with fakes: writing, the overwrite question, errors, no types, a cancelled folder, and unsafe paths.
- Visual Studio side:
  - It uses Visual Studio's own folder dialog (`IVsUIShell.GetDirectoryViaBrowseDlg`), starting in the .csd's folder.
  - The overwrite question is OK/Cancel with Cancel as the default.
  - The files are added to an older project where they sit inside its folder (as Create .csd).
- The text comes from the open document if the .csd is open (unsaved changes count), else from the file.
- After review:
  - A failing folder dialog is reported.
  - Files not added to an older project give one warning, not one per file.
  - A write that fails partway says how many files were written.
  - The error message quotes the first error, since the Error List is only filled while the diagram is open.
- "Same files as VS Code" rests on the shared engine call. Not checked in Visual Studio yet, including:
  - files in subfolders of an older project;
  - overwriting a .cs that is open with unsaved changes (Visual Studio then offers to reload it).

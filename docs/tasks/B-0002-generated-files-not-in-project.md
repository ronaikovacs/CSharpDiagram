---
id: B-0002
type: bug
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: review
priority: high
depends-on: []
---

# B-0002: Generated files missing from the project

## Description

Reported by the user on 2026-12-22 during T-0148: *Generate C# Skeleton…* into a subfolder of a project wrote the files, but neither the folder nor the files appeared in Solution Explorer.

## Cause

The host added files to the project of the `.csd`, not to the project of the target folder. In the log, `Shop\AbstractFactory.csd` (SDK-style) was generated into a subfolder of `Legacy` (older project), so nothing was added and no warning was shown.

## Fix

- `Conversion.OwningProject` picks the project whose folder holds the written file (the innermost if nested). It is used for every new file, *Create .csd* too.
- An older project gets the file with `ProjectItems.AddFromFile`. Tried in Visual Studio on a copy of `Legacy`: a file three folders deep was added in place (`Sub\Examples\Deep\A.cs`).
- Not a bug, but from the same check: Extension Manager showed only one sentence about the extension, so the manifest's description now says more.
- **Second cause**, found after the user's re-check on 2026-12-22: `GetCanonicalName` on the root of an older C# project gives its *folder*, not the project file. So Legacy was not recognised as a project at all. `VsConversionUi.ProjectFile` now asks `GetMkDocument`, which gives the file for both kinds.
- The Solution Explorer selection used the same call, so an older project's own node did not count as a project for *Create .csd* and *Add to Diagram*. Fixed with the same helper.
- Checked in Visual Studio in a separate profile, with a temporary hook that called `CreateFile` on a copy of the solution: new files three folders deep and an existing file were added to `Legacy`, and files already in the project were not added twice.

Known limits:

- A file in the folder of an unloaded project is not added to it.
- With two project files in one folder, the first one the solution lists gets the file.

## Acceptance criteria

- [x] Tests for the choice of project.
- [ ] The user sees the folder and files in Solution Explorer for an older project.

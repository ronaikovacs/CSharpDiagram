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

Known limits:

- A file in the folder of an unloaded project is not added to it.
- With two project files in one folder, the first one the solution lists gets the file.

## Acceptance criteria

- [x] Tests for the choice of project.
- [ ] The user sees the folder and files in Solution Explorer for an older project.

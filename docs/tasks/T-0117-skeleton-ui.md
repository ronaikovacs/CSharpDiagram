---
id: T-0117
type: task
phase: 17-export-and-skeletons
module: vscode
status: todo
priority: high
depends-on: [T-0116]
---

# T-0117: Host: *Generate C# Skeleton…*

## Description

A command *Generate C# Skeleton…* (editor title of a diagram, Command Palette, Explorer menu on a `.csd`) asks for a folder (default: the `.csd`'s folder), calls `csd/skeleton`, asks once before overwriting files (D-201) and writes the files as one workspace edit.

## Acceptance criteria

- [ ] Command and menus; errors in the `.csd` shown in Problems and a message, nothing written (D-199).
- [ ] Overwrite question with the count; *Cancel* writes nothing.
- [ ] Wiki (*Code and diagrams*) updated; tests for the parts without `vscode`.

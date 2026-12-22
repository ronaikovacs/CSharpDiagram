---
id: T-0151
type: task
phase: 21-polish
module: visualstudio
status: todo
priority: low
depends-on: []
---

# T-0151: Shorten the Visual Studio short description

## Description

The Marketplace cuts the short description at 200 characters, so it ends in "Free, MIT lice". Shorten `Description` in `src/Csd.VisualStudio/source.extension.vsixmanifest`. The page changes with the next release.

## Acceptance criteria

- [ ] `Description` has at most 200 characters, and a packaging test checks it.

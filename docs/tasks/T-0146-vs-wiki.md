---
id: T-0146
type: task
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: review
priority: low
depends-on: [T-0144]
---

# T-0146: Wiki: Visual Studio

## Description

Wiki pages: installing in Visual Studio, and where it differs from VS Code (menus, .NET lookup, colouring, Error List).

## Acceptance criteria

- [x] The wiki links both Marketplace pages.

## Notes (2026-12-21, night mode)

- New page `wiki/visual-studio/README.md`:
  - install (Manage Extensions, Marketplace page, VSIX file);
  - the .NET lookup order and the download bar;
  - a table of where VS Code's menus are in Visual Studio;
  - what is different: projects, the source folder, messages, pick lists, Roslyn colouring (18.13+), the Error List, themes, undo;
  - troubleshooting.
- Linked from the wiki index, the installation page and the troubleshooting page.
- The Visual Studio Marketplace link resolves only after the first publish (T-0149).
- After review:
  - The FAQ no longer says there is no Visual Studio version.
  - The page says "from version 1.1.0", because the Marketplace entry and the Releases file arrive with T-0147 and T-0149.
  - Removed F7, which is untested.
  - Explained where the sources and new files go.

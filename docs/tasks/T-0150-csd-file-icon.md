---
id: T-0150
type: task
phase: 21-polish
module: vscode, visualstudio
status: todo
priority: medium
depends-on: []
---

# T-0150: File icon for .csd

## Description

`.csd` files get their own icon in VS Code's Explorer and tabs and in Visual Studio's Solution Explorer, so they stand apart from `.cs` files.

- **Drawing:** one per editor, in the style of that editor's own `.cs` icon (looked up 2026-12-22), but with our own outlines, not copies:
  - VS Code (Seti theme): one flat colour, bold "C" with a small slanted "#"; `#519aba` on dark, `#498ba7` on light.
  - Visual Studio (`KnownMonikers.CSFileNode`): 1-pixel lines with round ends on a 16×16 grid, narrow "C" and upright "#"; `#11910d`, which Visual Studio recolours for dark themes itself.
  - Drafts, the user picks one: **boxed**, "C#" in a class box ([VS Code](../reports/img/2026-12-22-file-icon-vscode-boxed.svg), [Visual Studio](../reports/img/2026-12-22-file-icon-visualstudio-boxed.svg)); **arrow**, "C#" above a generalization arrow ([VS Code](../reports/img/2026-12-22-file-icon-vscode-arrow.svg), [Visual Studio](../reports/img/2026-12-22-file-icon-visualstudio-arrow.svg)).
- **VS Code:** `icon` (`light`, `dark`) on the `csd` language in `package.json`. It is a fallback: an icon theme with its own `.csd` icon wins, and a theme can switch language icons off (`showLanguageModeIcons: false`). The built-in Seti and Minimal themes do not.
- **Visual Studio:** an `.imagemanifest` with the image, and `DefaultIconMoniker` under `ShellFileAssociations\.csd` in a `.pkgdef`, as Visual Studio's own components do.

Not included: the icon in Windows File Explorer.

## Acceptance criteria

- [ ] The user has picked the drawing.
- [ ] VS Code shows the icon in the Explorer and on tabs, in a light and a dark theme.
- [ ] Visual Studio shows the icon in Solution Explorer, in a light and a dark theme.
- [ ] The icon is readable at 16×16.
- [ ] Packaging tests check that both VSIX files contain the icon and its registration.

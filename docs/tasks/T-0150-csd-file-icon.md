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

- **Drawing:** our own "C#" letters with a UML element, not the official C# logo. Drafts: [A](../reports/img/2026-12-22-file-icon-a.svg) letters in a class box, [B](../reports/img/2026-12-22-file-icon-b.svg) letters above a generalization arrow, [C](../reports/img/2026-12-22-file-icon-c.svg) class box with a generalization arrow, no letters. The user picks one.
- **VS Code:** `icon` (`light`, `dark`) on the `csd` language in `package.json`. It is a fallback: an icon theme with its own `.csd` icon wins, and a theme can switch language icons off (`showLanguageModeIcons: false`). The built-in Seti and Minimal themes do not.
- **Visual Studio:** an `.imagemanifest` with the image, and `DefaultIconMoniker` under `ShellFileAssociations\.csd` in a `.pkgdef`, as Visual Studio's own components do.

Not included: the icon in Windows File Explorer.

## Acceptance criteria

- [ ] The user has picked the drawing.
- [ ] VS Code shows the icon in the Explorer and on tabs, in a light and a dark theme.
- [ ] Visual Studio shows the icon in Solution Explorer, in a light and a dark theme.
- [ ] The icon is readable at 16×16.
- [ ] Packaging tests check that both VSIX files contain the icon and its registration.

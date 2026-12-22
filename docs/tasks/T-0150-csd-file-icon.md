---
id: T-0150
type: task
phase: 21-polish
module: vscode, visualstudio
status: done
priority: medium
depends-on: []
---

# T-0150: File icon for .csd

## Description

`.csd` files get their own icon in VS Code's Explorer and tabs and in Visual Studio's Solution Explorer, so they stand apart from `.cs` files.

- **Drawing:** one per editor, in the style of that editor's own `.cs` icon (looked up 2026-12-22), but with our own outlines, not copies:
  - VS Code (Seti theme): one flat colour, bold "C" with a small slanted "#"; `#519aba` on dark, `#498ba7` on light.
  - Visual Studio (`KnownMonikers.CSFileNode`): 1-pixel lines with round ends on a 16×16 grid, narrow "C" and upright "#"; `#11910d`, which Visual Studio recolours for dark themes itself.
  - "C#" in a class box, picked by the user 2026-12-22 over "C#" above a generalization arrow: [VS Code](../reports/img/2026-12-22-file-icon-vscode-boxed.svg) (solid box, letters cut out), [Visual Studio](../reports/img/2026-12-22-file-icon-visualstudio-boxed.svg) (outline).
- **VS Code:** `icon` (`light`, `dark`) on the `csd` language in `package.json`. It is a fallback: an icon theme with its own `.csd` icon wins, and a theme can switch language icons off (`showLanguageModeIcons: false`). The built-in Seti and Minimal themes do not.
- **Visual Studio:** an `.imagemanifest` with the image, and `DefaultIconMoniker` under `ShellFileAssociations\.csd` in a `.pkgdef`, as Visual Studio's own components do.

Not included: the icon in Windows File Explorer.

## Acceptance criteria

- [x] The user has picked the drawing.
- [x] VS Code shows the icon in the Explorer (seen) and on tabs, in a light and a dark theme.
- [x] Visual Studio shows the icon in Solution Explorer, in a light and a dark theme.
- [x] The icon is readable at 16×16.
- [x] Packaging tests check that both VSIX files contain the icon and its registration.

## Notes

- 2026-12-22 (night mode): seen in VS Code with its default dark and light themes, with a throwaway profile (Explorer; not on a `.csd` tab, as the extension does not start there). Visual Studio was in use, so its icon was only rendered from the file; the check in Solution Explorer is part of T-0158.
- 2026-12-22, the user's check: VS Code works; Visual Studio showed no icon. The image was a loose XAML file, which Visual Studio's image library refuses ("Unsupported URI syntax") without telling anyone. Now the image is compiled into `Csd.VisualStudio.dll` (uncompiled XAML gives no picture either), `Images/Csd.imagemanifest` points into the assembly, and `ProvideBindingPath` lets Visual Studio find it. `CsdFileIconAttribute` writes the registration into the `.pkgdef`.
- 2026-12-22: the user checked the icon in both editors; it works.

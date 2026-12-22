---
id: B-0003
type: bug
phase: 99-maintenance
module: canvas
status: review
priority: high
depends-on: []
---

# B-0003: Diagram lines too faint in light and dark themes

## Description

Found on 2026-12-22 while taking the Marketplace screenshots: relationship lines and box borders were hard to see in Visual Studio, with a contrast of about 1.5:1 against the background. VS Code uses the same canvas and the same kind of colour.

## Cause

The line colour was the theme's widget border colour (`--vscode-editorWidget-border`), which themes keep faint on purpose.

## Fix

- The line colour is 60% of the theme's text colour mixed into its background, in both editors (approved by the user from before/after pictures; those showed 55%, raised to 60% so VS Code's default light theme stays above 3:1 on boxes too).
- On boxes with a user colour (always pastel), the separators are a fixed grey in every theme, like their dark text.
- High contrast themes still use their own border colour. The SVG export keeps its fixed dark grey.
- A theme whose own text is pale stays lower (Solarized Light: about 2:1).

## Acceptance criteria

- [x] 3:1 or more in the default light and dark themes of Visual Studio and VS Code (`styles.test.ts`).
- [x] Looked at in Visual Studio (light and dark), and in the canvas dev harness with VS Code's default theme colours.

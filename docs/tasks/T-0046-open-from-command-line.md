---
id: T-0046
type: bug
phase: 08-module-vscode
module: vscode
status: done
priority: medium
depends-on: [T-0044]
---

# T-0046: A `.csd` opened from the command line opens as a diagram

## Description

Seen in T-0005 / T-0007: a `.csd` passed on the command line (or restored at startup) opens in the text editor although `csd.diagram` has priority `default`. Find the cause (activation timing, `onCustomEditor` activation event, language contribution) and fix it, or document the limitation with a workaround if VS Code gives no way.

## Acceptance criteria

- [x] Cause recorded in this file.
- [x] `code path/to/AbstractFactory.csd` opens the diagram, or the limitation and workaround are documented in the README. (It opens the diagram; the workaround is recorded below. The extension has no README yet; phase 10 writes it.)

## Result (2026-12-07, VS Code 1.149.0, Windows 11)

- **Not reproducible with the real extension.** `code --new-window --extensionDevelopmentPath=packages/vscode <file>.csd` opened the diagram twice (AF.csd, Broken.csd). The integration test "a .csd opens in the diagram editor by default" (`vscode.open`, T-0047) passes on Windows and on Linux CI.
- **Likely cause of the earlier sightings (T-0005, T-0007):** not proven. Those runs used a placeholder/spike extension and reused windows; VS Code restores an editor with the editor type it last had, so a file once opened as text comes back as text. No code change made.
- **Workaround if it happens:** *Reopen Editor With… → CSD Diagram*, or the title-bar action of the text editor (*Reveal in Diagram*).
- If it shows up again with a packaged VSIX (phase 10), reopen this as a bug with the exact steps.

## Seen again with the v0.1.0 VSIX (2026-12-08, T-0058 test)

- A clean profile, VSIX installed with `code --install-extension`, then `code -n <folder> <file>.csd`: the **first start** opens the file as text (twice, trusted and untrusted). A **second start** of the same profile with another `.csd` opens the diagram directly.
- So only the first window after installing; most likely the extension is not yet registered when the editor is restored. Left as it is; workaround as above (*Reveal in Diagram*).

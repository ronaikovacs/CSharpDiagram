---
id: T-0046
type: bug
phase: 08-module-vscode
module: vscode
status: todo
priority: medium
depends-on: [T-0044]
---

# T-0046: A `.csd` opened from the command line opens as a diagram

## Description

Seen in T-0005 / T-0007: a `.csd` passed on the command line (or restored at startup) opens in the text editor although `csd.diagram` has priority `default`. Find the cause (activation timing, `onCustomEditor` activation event, language contribution) and fix it, or document the limitation with a workaround if VS Code gives no way.

## Acceptance criteria

- [ ] Cause recorded in this file.
- [ ] `code path/to/AbstractFactory.csd` opens the diagram, or the limitation and workaround are documented in the README.

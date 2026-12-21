---
id: T-0137
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: review
priority: high
depends-on: [T-0134]
---

# T-0137: Settings in Tools → Options

## Description

The settings of `csd.*` in VS Code (type-level edge form, route jog threshold, minimum stub, grid) on an options page, passed to the engine per request as in VS Code.

## Acceptance criteria

- [x] Each setting changes the next edit as in VS Code (read for each edit; mapping unit-tested, the page itself is seen by the user in T-0138).
- [x] Defaults equal VS Code's.

## Result

- Tools → Options → CSD → General (`Settings/CsdOptionsPage`): type-level edge form, jog threshold, minimum stub, grid, with VS Code's defaults and descriptions.
- `Settings/CsdSettings` maps them to `EditSettings` like `settings.ts`, read for every edit. **D-211:** an options page cannot tell whether the user changed a value, so the jog threshold follows the grid while it is at its default 4 (VS Code: while the user has not set it).
- 11 unit tests; `check-in-vs.ps1` still opens the diagram with the page registered.

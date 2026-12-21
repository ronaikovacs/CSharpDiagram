---
id: T-0141
type: task
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: review
priority: high
depends-on: []
---

# T-0141: Command table, engine calls, Restart Engine

## Description

Add the Visual Studio command table (`CsdCommands.vsct`) with all CSD commands, their menus (Solution Explorer file, folder and project nodes; the document tab; the code view; *Extensions → CSD*) and names. Add the engine calls the commands need. *Restart Engine* resets the engine client and renders open diagrams again.

## Acceptance criteria

- [x] Every VS Code command has a Visual Studio command with the same title, or a documented reason why not.
- [x] `EngineClient` has `CreateAsync`, `AddTypesAsync`, `UpdateAsync`, `SkeletonAsync`, `ExportAsync`, tested on the example.
- [x] *Restart Engine* restarts the engine; open diagrams render again.
- [x] Commands are only visible where they apply (for example, *Generate C# Skeleton* only on `.csd`).

## Notes (2026-12-21)

- `CsdCommands.vsct`: ten commands with VS Code's titles. *Add Referenced Type* stays the canvas's own menu item, as in VS Code. Placed in Solution Explorer (file, folder, project and multi-select menus), the diagram's document tab, the code view's context menu (*Reveal in Diagram*), and *Extensions → CSD*. Each has a canonical name (`CSD.*`) for Feature Search and key bindings.
- `Commands/CommandRules.cs` (pure, tested) holds the `when` clauses. `Commands/CsdCommands.cs` reads Solution Explorer's selection and the active document.
- The package loads in the background when a solution opens, so the Solution Explorer commands are there without opening a diagram first.
- `EngineClient`: `CreateAsync`, `AddTypesAsync`, `UpdateAsync`, `SkeletonAsync`, `ExportAsync`, and `Restart()`. A requested restart ends the engine without counting it as a crash.
- Done ahead of T-0144 because they are one line each: *Open as Code* and *Arrange All*. The conversion and export commands log that they come with T-0142 / T-0144.
- Not checked in Visual Studio yet. Menus are checked by hand in T-0148.
- After review:
  - Menu checks never throw, and one menu opening reads the selection once.
  - The solution node and references count as "other", so they hide Create/Add.
  - Several selected projects are covered.
  - Roslyn now warms up when the first `.csd` opens, not at every solution open.
  - A restart during an engine start closes that engine as soon as it is up.
- Known limits, checked in T-0148:
  - The document tab's menu acts on the active document. Visual Studio may not activate a tab on right-click.
  - The *Extensions → CSD* Create/Add entries only show while Solution Explorer is the active window.
- Checked by the user on 2026-12-21 in a test solution: all menus show where expected.

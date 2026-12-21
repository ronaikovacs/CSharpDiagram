---
id: T-0141
type: task
phase: 20-visual-studio-commands-and-release
module: visualstudio
status: todo
priority: high
depends-on: []
---

# T-0141: Command table, engine calls, Restart Engine

## Description

Add the Visual Studio command table (`CsdCommands.vsct`) with all CSD commands, their menus (Solution Explorer file, folder and project nodes; the document tab; the code view; *Extensions → CSD*) and names. Add the engine calls the commands need. *Restart Engine* resets the engine client and renders open diagrams again.

## Acceptance criteria

- [ ] Every VS Code command has a Visual Studio command with the same title, or a documented reason why not.
- [ ] `EngineClient` has `CreateAsync`, `AddTypesAsync`, `UpdateAsync`, `SkeletonAsync`, `ExportAsync`, tested on the example.
- [ ] *Restart Engine* restarts the engine; open diagrams render again.
- [ ] Commands are only visible where they apply (for example, *Generate C# Skeleton* only on `.csd`).

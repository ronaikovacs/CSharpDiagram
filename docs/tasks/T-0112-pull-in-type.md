---
id: T-0112
type: task
phase: 16-layout-and-growing
module: vscode
status: todo
priority: medium
depends-on: []
---

# T-0112: Pull in a type the diagram only names

## Description

A box's menu gets *Add Referenced Type…*. The engine lists, per box, the types it names (base types, member types, parameter types) that are not boxes in the diagram (`Box.references`). The canvas asks the host (`pullIn { box }`); the host finds their declarations in the workspace's `.cs` files (same search as *Add to Diagram*), shows a multi-select quick pick (type and file), and calls `csd/addTypes` with the chosen files and `types` (only those types are added).

## Acceptance criteria

- [ ] Contract (additive): `Box.references`, canvas message `pullIn`, `ConvertParams.types`; diagram-contract updated, TypeScript generated.
- [ ] Engine: `references` holds simple names, without C# keywords and without types already drawn; `csd/addTypes` with `types` adds only the named types.
- [ ] Host: quick pick of the found declarations; nothing found gives an information message; one undo step.
- [ ] Tests on engine, canvas and host; wiki updated.

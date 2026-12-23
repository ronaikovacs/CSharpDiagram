---
id: T-0164
type: task
phase: 22-templates-and-qualifiers
module: contracts, model, diagram, editing, canvas, export
status: todo
priority: high
depends-on: [T-0163]
---

# T-0164: UML template box as a file setting

## Description

Decisions Q1 and Q2. With a new file setting (working name `[diagram: ShowTemplateBoxes]`), generic types are drawn as UML does: `Repository` in the header and a dashed box with `T : IEntity` at the top right corner.

- Off by default: `Repository<T>` stays, without constraints.
- **Several type parameters:** one line per parameter in the one dashed box, each with its constraints as written (`TKey : notnull`, `TValue : IEntity`).
- A checkbox in *Diagram Settings* switches it.
- To settle in the spec first: the size and place of the dashed box, where lines may end on the sides it covers, and how routing, auto-arrange and the picture's edges take it into account. `Position` stays the corner of the class box.

## Acceptance criteria

- [ ] Files without the setting are drawn exactly as before.
- [ ] Types with one, two and three parameters are drawn correctly.
- [ ] The setting can be switched in the popup in both editors (one undo step) and is written into the file.
- [ ] Lines, notes and *Arrange* keep clear of the dashed box; it moves with its class.
- [ ] The SVG shows the box; the Mermaid export is unchanged.
- [ ] Readable in light, dark and high contrast themes.

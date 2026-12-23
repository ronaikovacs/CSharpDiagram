---
id: T-0164
type: task
phase: 22-templates-and-qualifiers
module: contracts, model, diagram, editing, canvas, export
status: review
priority: high
depends-on: [T-0163]
---

# T-0164: UML template box as a file setting

## Description

Decisions Q1 and Q2. With a new file setting, `[diagram: ShowTemplateBoxes]`, generic types are drawn as UML does: `Repository` in the header and a dashed box with `T : IEntity` at the top right corner.

- Off by default: `Repository<T>` stays, without constraints.
- **Several type parameters:** one line per parameter in the one dashed box, each with its constraints as written (`TKey : notnull`, `TValue : IEntity`).
- A checkbox in *Diagram Settings* switches it.

## Acceptance criteria

- [x] Files without the setting are drawn exactly as before.
- [x] Types with one, two and three parameters are drawn correctly.
- [x] The setting can be switched in the popup in both editors (one undo step) and is written into the file.
- [x] Lines, notes and *Arrange* keep clear of the dashed box; it moves with its class.
- [x] The SVG shows the box; the Mermaid export is unchanged.
- [x] Readable in light, dark and high contrast themes.

## Notes

- D-233: the attribute is `ShowTemplateBoxes`, written like `ShowTypeVisibility`. The dashed box starts right of the middle of the class box, so a line can still reach the middle of the top side; a long constraint makes it reach further right.
- D-234: the model lists `typeParameters` with their constraints for every generic type, with either drawing: T-0165 needs them.
- Lines end on the class box, never on the dashed one. A line whose end is written on the covered part of the top side is still drawn there.
- A qualifier box next to the dashed box slides along the border, clear of it.
- Also from the review of T-0163: between two boxes side by side, the binding label now stands above or below them.

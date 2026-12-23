---
id: T-0163
type: task
phase: 22-templates-and-qualifiers
module: contracts, diagram, canvas, export
status: todo
priority: medium
depends-on: [T-0159]
---

# T-0163: Binding label on the line to a generic base type

## Description

Decision Q3: **always**, with either drawing of the generic type. `class OrderRepository : Repository<Order>` gets the label `«bind» T → Order` on its line to `Repository<T>`.

- For generalizations and realizations; the line keeps its kind. Several parameters: `«bind» TKey → string, TValue → Order`.
- The engine places the label clear of the boxes; it cannot be moved in this phase.
- Existing diagrams with generic base types change: they get the label.
- A parameter passed on under its own name is left out (the user, 2026-12-23): `Repository<T> : IRepository<T>` gets no label, and `OrderMap<TKey> : Map<TKey, Order>` only `«bind» TValue → Order`.
- Spec first: csd-syntax 5.1, a new label role in diagram-contract 4.2.

## Acceptance criteria

- [ ] The label shows in the diagram, the SVG and the Mermaid export.
- [ ] Several parameters are listed in order; `T → T` never shows.
- [ ] Labels do not cover boxes; dense diagrams were looked at.
- [ ] Lines to base types that are not generic look as before.

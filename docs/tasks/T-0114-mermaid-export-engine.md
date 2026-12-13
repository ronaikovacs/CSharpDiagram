---
id: T-0114
type: task
phase: 17-export-and-skeletons
module: export
status: review
priority: high
depends-on: []
---

# T-0114: Engine: Mermaid `classDiagram` export

## Description

`diagram/export` with `format: "mermaid"` returns a Mermaid `classDiagram` built from the `DiagramModel` in `Csd.Core.Export` (D-196, D-197): types with stereotypes (`<<interface>>`, `<<abstract>>`, `<<enumeration>>`, `<<record>>` …), members with visibility, `$` for static and `*` for abstract, relationships (`<|--`, `<|..`, `-->`, `o--`, `*--`, `..>`, nesting) with multiplicities and role names, notes, and the title as front matter. Layout is lost.

## Acceptance criteria

- [x] `ExportFormat.Mermaid` in Contracts, diagram-contract 6.2 and the generated TypeScript.
- [x] Both examples' output renders on GitHub (checked by pasting into a Markdown file in a PR or with the Mermaid CLI if available); golden files for both.
- [x] Hidden types and members are left out; generic types, nested types, enums and delegates come out valid.
- [x] Tests for every edge kind, stereotype and escaping (names with `<`, `>`, `[`, `"`).

## Notes

- `MermaidExporter.Export(model)` (public, `Csd.Core.Export`): only Contracts, no new dependency. `CsdService.Export` picks it for `format: "mermaid"`.
- Checked with Mermaid 11 (the major version GitHub uses) in a browser: both examples and a sample with nested generics, all edge kinds, notes and quotes render without errors. Golden files: `tests/fixtures/export/*.mmd`.
- D-202: collapsed boxes have no members; ids are the type's own name when unique; generics as `#lt;`/`#gt;`.
- Mermaid has no nesting line: `Outer -- Inner : nested`. A qualifier is added to the role name.
- Review: one blocker, fixed: members without a spec (indexers, operators …) leaked the C# member style (`public`, `{ get; set; }`); they now get the UML visibility symbol without accessor list or `;`. Also fixed: `<`/`>` in notes and multiplicities, YAML escaping of the title, ids that are Mermaid keywords (`T_` prefix), empty multiplicities. Left: one stereotype per class (Mermaid allows one: an abstract record shows `<<record>>`), tuples in signatures display oddly, notes on members or lines go to their box.

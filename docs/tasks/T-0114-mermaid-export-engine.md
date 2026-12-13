---
id: T-0114
type: task
phase: 17-export-and-skeletons
module: export
status: todo
priority: high
depends-on: []
---

# T-0114: Engine: Mermaid `classDiagram` export

## Description

`diagram/export` with `format: "mermaid"` returns a Mermaid `classDiagram` built from the `DiagramModel` in `Csd.Core.Export` (D-196, D-197): types with stereotypes (`<<interface>>`, `<<abstract>>`, `<<enumeration>>`, `<<record>>` …), members with visibility, `$` for static and `*` for abstract, relationships (`<|--`, `<|..`, `-->`, `o--`, `*--`, `..>`, nesting) with multiplicities and role names, notes, and the title as front matter. Layout is lost.

## Acceptance criteria

- [ ] `ExportFormat.Mermaid` in Contracts, diagram-contract 6.2 and the generated TypeScript.
- [ ] Both examples' output renders on GitHub (checked by pasting into a Markdown file in a PR or with the Mermaid CLI if available); golden files for both.
- [ ] Hidden types and members are left out; generic types, nested types, enums and delegates come out valid.
- [ ] Tests for every edge kind, stereotype and escaping (names with `<`, `>`, `[`, `"`).

# CSD — Vision

> Status: **Draft** · Product scope for the first release (v1) of the VS Code extension.

## Purpose

C# developers want UML class diagrams that stay close to their code: easy to create from existing types, easy to read and diff as text, and easy to lay out by hand. CSD (C# Diagram) stores a class diagram as a `.csd` file: valid C# declarations plus layout attributes ([csd-syntax.md](csd-syntax.md)). The VS Code extension opens such a file as a drag-and-drop diagram.

## Users

- **C# developers** documenting or designing a codebase, who already use VS Code.
- **Reviewers and readers** who see `.csd` files in pull requests and want them readable as text.

## Functions

| Priority | Function | Notes |
|---|---|---|
| **Must** | Open a `.csd` as a diagram (default editor) | Boxes, members, edges, notes as specified in csd-syntax.md |
| **Must** | Edit the diagram by drag and drop | Move and resize boxes; reroute edges, add/remove corners, move anchors and labels; notes; collapse, color, edge kind, hide/show ([app-decisions.md](app-decisions.md), *Route editing*) |
| **Must** | Two-way editing through the text | Canvas edits become minimal text edits; text edits re-render the diagram; one undo stack |
| **Must** | Open as code | The normal text editor with C# colouring (`csd` language); engine diagnostics in the Problems panel |
| **Must** | Create `.csd` from `.cs` files or folders | Explorer context menu, save dialog (csd-syntax 6.1) |
| **Must** | Add to Diagram | *Add to Diagram* command on `.cs` files/folders (Explorer context menu, multi-select) |
| **Could** | Add to Diagram by drop | Drop `.cs` files on the diagram; VS Code does not deliver Explorer drops to the webview (spike T-0005), so this is postponed |
| **Should** | Update from code | Refresh the model from changed code, keeping diagram attributes (csd-syntax 6.2) |
| **Should** | Export as SVG | |

## Non-goals for v1

- Mermaid export (later).
- Language server for the code view: completion, hover and attribute diagnostics while typing (later; noted in [app-decisions.md](app-decisions.md)).
- The `Csd` attribute library / NuGet package (later; not needed while the code view is the `csd` language).
- Visual Studio extension (after v1; reuses engine and canvas).
- Auto-arrange command (after v1; ADR 0010 decides its layout algorithm).
- "Pull in" of referenced types (csd-syntax 5.1; after v1).
- Skeleton generation `.csd` → C# (csd-syntax 6.3; later).
- Project loading (`.csproj` / `.sln`); v1 reads files and folders directly.
- Diagram types other than class diagrams; diagonal edge routes.

## Platforms

VS Code ≥ 1.100 on Windows, macOS and Linux. The engine is a framework-dependent .NET 10 application; the .NET runtime is acquired through Microsoft's .NET Install Tool extension ([ADR 0003](adr/0003-engine-dotnet10-framework-dependent.md)).

## Glossary

| Term | Meaning |
|---|---|
| `.csd` | A class diagram file: C# declarations plus diagram attributes |
| Model | The types and members declared in a `.csd` |
| Diagram attribute | An attribute in namespace `Csd` (`Position`, `Draw`, …) carrying layout or display metadata |
| Box | The drawn rectangle of a type |
| Edge | A drawn relation: generalization, realization, association, aggregation, composition, dependency, nesting |
| Anchor | Where an edge meets a box: a side and a position on it (`From`, `To`) |
| Route | The path of an edge: `From` anchor plus `Draw` segment lengths, completed automatically to the `To` end |
| Canonical form | The normalized way the editor writes a route (csd-syntax 4.7) |
| Engine | The .NET process that parses, lays out and rewrites `.csd` text |
| Canvas | The web UI (TypeScript + SVG) that draws the diagram and handles gestures |
| Host | The editor extension (VS Code now, Visual Studio later) that owns the document |
| Diagram model | The JSON the engine sends to the canvas (diagram-contract 4) |
| Canvas edit | A user action in diagram terms, sent by the canvas (diagram-contract 5) |
| Fixture | A `.csd` with its expected diagram model and edit results, shared by all components |

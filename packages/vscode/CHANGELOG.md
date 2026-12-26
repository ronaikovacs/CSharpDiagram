# Changelog

What changed in each release of CSD (C# Diagram). Versions follow [Semantic Versioning](https://semver.org/).

## 1.3.1 — 2026-12-26

- Several qualified associations from one small box no longer hide each other's qualifiers: the box grows to fit them, also beyond a size you set. Lines you shaped by hand at such a box can start a little lower or further right than before.

## 1.3.0 — 2026-12-26

- **Qualified associations** show the qualifier's own name: `[Qualifier("sku")] Dictionary<string, Product>` is drawn with `sku : string`. A tuple key gives several qualifiers, `Dictionary<(string shelf, int slot), Product>`. Lookups and frozen dictionaries are qualified associations too.
- Add, rename and remove qualifiers in the association popup (double-click the qualifier, role name or multiplicity). A qualified association can be `0..1` or `*`.
- The line to a generic base type says how its type parameters are bound: `«bind» T → Order`. Several are on a line each.
- **Type parameters in a dashed box**, as UML draws them, with their constraints: a new option in **Diagram Settings…**, off by default.
- **Type Parameters…** in a type's right-click menu adds, renames, removes and constrains type parameters. The rest of the file follows; a new one is filled in as `object` where the type is used.
- The diamond of a qualified aggregation or composition is no longer hidden under the qualifier box.

## 1.2.0 — 2026-12-22

- `.csd` files have their own icon in VS Code and Visual Studio. In VS Code, an icon theme with its own icon for `.csd` still wins.
- The first or last segment of a line can be dragged past its box: a new segment then joins it to the side it was dragged past.
- Dragging a segment always moves all of it, from corner to corner. Before, some lines split at an invisible point.

## 1.1.0 — 2026-12-22

- **CSD is now also an extension for Visual Studio 2026**: [C# Diagram (CSD) for Visual Studio](https://marketplace.visualstudio.com/items?itemName=ronaikovacs.csd-visualstudio), with the same diagrams, files and engine. Both extensions share one version from now on.
- Diagram lines and box borders are easier to see in light and dark themes.
- Lines that share a path into one arrowhead are drawn exactly on top of each other; before, they could be about a pixel apart.

## 1.0.0 — 2026-12-20

- First release on the Visual Studio Marketplace, as `ronaikovacs.csd-vscode`. If you installed an earlier version from a VSIX file (`csd.csd-vscode`), uninstall it first: VS Code treats it as a different extension.

## 0.6.0 — 2026-12-15

- **Export as Mermaid…** writes the diagram as a Mermaid `classDiagram`, to a `.mmd` file or the clipboard (GitHub draws it in a ` ```mermaid ` block).
- **Generate C# Skeleton…** writes one compilable `.cs` file per type into a folder you pick; methods throw `NotImplementedException`.

## 0.5.0 — 2026-12-13

- **Arrange All** and **Arrange Selection** lay boxes out in layers, bases above derived types.
- **Add Referenced Type** pulls a type that a box only names into the diagram, from the C# files in the workspace.

## 0.4.0 — 2026-12-13

- Large diagrams are much faster: results are cached and overlap checks are quicker.
- Lines that share a path are drawn once where they run together.
- Drag a rectangle on the background to select several boxes and move them at once.
- Hovering a box shows its + icons.

## 0.3.0 — 2026-12-11

- A palette bar adds classes, interfaces, records, enums and more.
- Rename and delete types; delete with the `Delete` key; remove base types.
- Add and edit constructors in the member form.
- Associations get an open arrow head; multiplicity `1` is no longer shown.

## 0.2.1 — 2026-12-10

- The member form stays inside the view.

## 0.2.0 — 2026-12-10

- Add, edit and delete members from the diagram, with a member form and + buttons; add base types.
- Draw relationships with a connector handle and a menu of line endings.
- Change access, type kind, member names and multiplicities from the right-click menu.
- **Diagram Settings** for the file's settings.

## 0.1.2 — 2026-12-08

- Line ends can be dragged without selecting, moved to another side and snapped to sibling lines.
- Double-click a line to straighten it; colours are picked from a swatch grid.
- Drawn routes follow moved boxes and fixed sides.

## 0.1.1 — 2026-12-08

- The extension also works in untrusted folders.

## 0.1.0 — 2026-12-07

- First version: open a `.csd` file as a drag-and-drop UML class diagram, with the code view one command away.
- Create a `.csd` from C# files, add types from code, update a diagram from code.
- **Export as SVG**.
- Pan with the right mouse button; a left drag on the background no longer pans.

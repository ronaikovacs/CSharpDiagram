[← CSD wiki](../README.md)

# Code and Diagrams

CSD can start a diagram from your existing C# code and keep it in step later. Your `.cs` files are only read, never changed.

| Command | Where | What it does |
|---|---|---|
| **Create .csd** | right-click a `.cs` file or folder in the Explorer | makes a new diagram from that code |
| **Add to Diagram** | right-click `.cs` files or folders in the Explorer | adds their types to the diagram you have open |
| **Add Referenced Type…** | right-click a box in the diagram | lists the types the box uses (base types, member and parameter types) that are found in your workspace but not in the diagram; pick some to add them |
| **Update from Code** | editor title bar of a diagram | refreshes the diagram from the code, keeping your layout |
| **Generate C# Skeleton…** | editor title bar of a diagram ("…" menu), or right-click a `.csd` in the Explorer | writes one `.cs` file per type into a folder you pick |
| **Open as Code** | editor title bar of a diagram | shows the `.csd` as text |
| **Reveal in Diagram** | right-click in the text of a `.csd` | goes back to the diagram |
| **Export as SVG** | editor title bar of a diagram | saves a picture |
| **Export as Mermaid** | editor title bar of a diagram | saves a `.mmd` file or copies Mermaid text (no layout) |

All commands except **Add Referenced Type…** are also in the Command Palette (`Ctrl+Shift+P`) under **CSD:**.

## Make a diagram from code

1. In the Explorer, right-click a `.cs` file or a folder → **Create .csd**.
2. Choose where to save the `.csd` (it suggests the same folder and name).
3. The diagram opens. Boxes are placed in a grid; drag them where you want.

What CSD keeps and drops:

| Kept | Dropped |
|---|---|
| types, members, signatures | method and property bodies |
| XML doc comments (shown as tooltips) | field initializers (`const` values stay) |
| generics and constraints | real attributes like `[Obsolete]` |
| nested types | static constructors, finalizers |

Records are written out: `record OrderLine(Product Product, int Quantity)` becomes a record with two `{ get; init; }` properties and a constructor, so you can put attributes on each property.

## Choose which types are in the diagram

Big folders give big diagrams. Two ways to trim:

- **Hide** boxes you don't need (right-click → **Hide**). They stay in the file.
- Set **Include** / **Exclude** patterns in **Diagram Settings…**, e.g. include `Shop.Orders.*`, exclude `Shop.Orders.Internal.*`. **Update from Code** then brings in only those.

## Keep the diagram up to date

When the code changes, click **Update from Code**. CSD reads the code again and:

- keeps positions, routes, notes and colours of everything it finds again;
- adds new types and members (new boxes are placed in a free spot);
- removes what is gone from the code.

Types are matched by their full name, members by name and parameter types. **A rename in the code looks like "removed + added"**, so the renamed box loses its layout and is placed again.

## Start the code from a diagram

Designed the classes first? **Generate C# Skeleton…** turns the diagram into code you can build on:

- You pick a folder (the diagram's folder is offered). Each type gets its own file, in subfolders by namespace: `Shop.Orders.Order` → `Shop/Orders/Order.cs`.
- Methods and constructors get `throw new NotImplementedException();`; properties stay automatic. Bodies you already wrote in the `.csd` are kept.
- Diagram attributes (`Position`, `Note`, …) and `using Csd;` are left out; doc comments stay.
- If some files already exist, you are asked once before they are overwritten. **Undo** in the Explorer (`Ctrl+Z`) removes the files it created; files it overwrote may not come back, so commit first.
- A diagram with errors is not generated: fix the errors in **Problems** first.

## Edit the text directly

The `.csd` is plain C#, so you can always edit it by hand: **Open as Code**, type, switch back. The diagram follows the text. Problems (like a typo in an attribute) show in VS Code's **Problems** panel.

To learn the format, read [CSD Files Explained](../csd-files/README.md).

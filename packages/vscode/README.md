# C# Diagram (CSD)

**Draw UML class diagrams in VS Code. Save them as plain C#.**

A `.csd` file is a C# file with type declarations and a few layout attributes. VS Code opens it as a diagram you can drag around. Every change you make in the diagram is written back into the C# text, so the file stays readable, diffable and easy to review.

![A class diagram in CSD](images/diagram.png)

## Features

- **Edit as a diagram.** Drag boxes, add classes, interfaces, records and enums from the palette, add and edit members in a form, draw relationships with the connector handle.
- **The text is the source of truth.** Lines come from the code: a property of type `Customer` *is* the association. Open the same file as code at any time (**Open as Code**); both views stay in step, and undo works across them.
- **Templates and qualifiers.** Edit type parameters and constraints, show them in UML's dashed box, and draw dictionaries and lookups as qualified associations with named qualifiers.
- **From code to diagram.** **Create .csd** from C# files, **Add to Diagram**, **Update from Code**, **Add Referenced Type**.
- **From diagram to code.** **Generate C# Skeleton…** writes one compilable `.cs` file per type.
- **Layout.** **Arrange All** and **Arrange Selection** lay boxes out in layers; line routes can be drawn by hand.
- **Export.** **Export as SVG** and **Export as Mermaid** (a `classDiagram` for GitHub and other Markdown).

## The idea in 30 seconds

```csharp
using Csd;

[Position(40, 40)]
public class Order
{
    public Customer Buyer { get; }               // drawn as a line to Customer
    [Composition]
    public List<OrderLine> Lines { get; }        // drawn as a filled diamond, multiplicity *
}

[Position(360, 40)]
public class Customer { public string Name { get; } }

[Position(40, 240)]
public class OrderLine { public int Quantity { get; } }
```

## Getting started

1. Install the extension. VS Code also installs Microsoft's **.NET Install Tool**, which CSD needs.
2. Create a file ending in `.csd` (or run **CSD: Create .csd** on C# files in the Explorer). It opens as a diagram.
3. Click **+ Class** in the palette, drag the box, right-click it for more.

The first time, CSD may download the **.NET 10 runtime** through the .NET Install Tool (about 10 seconds). If .NET 10 or later is installed, it is used.

The [wiki](https://github.com/ronaikovacs/CSharpDiagram/wiki) has a [10-minute tutorial](https://github.com/ronaikovacs/CSharpDiagram/wiki/Basic-Concept#your-first-diagram), the [syntax](https://github.com/ronaikovacs/CSharpDiagram/wiki/Syntax) with a picture for each concept, [how-tos](https://github.com/ronaikovacs/CSharpDiagram/wiki/Diagram-Editing), the [mouse and keyboard reference](https://github.com/ronaikovacs/CSharpDiagram/wiki/Shortcuts) and [troubleshooting](https://github.com/ronaikovacs/CSharpDiagram/wiki/Problems-and-FAQ).

## Commands

| Command | Where |
|---|---|
| Create .csd | Explorer right-click on C# files, Command Palette |
| Add to Diagram | Explorer right-click on C# files or folders |
| Update from Code | editor title menu of a diagram, Command Palette |
| Generate C# Skeleton… | Explorer right-click on a `.csd`, editor title menu, Command Palette |
| Open as Code, Reveal in Diagram | editor title, Command Palette |
| Export as SVG, Export as Mermaid | diagram background menu, editor title menu, Command Palette |
| Arrange All, Arrange Selection | diagram right-click menu (Arrange All also in the Command Palette) |
| Add Referenced Type… | right-click a box that names types not in the diagram |
| Restart Engine | Command Palette |

## Requirements

- VS Code 1.100 or later, on Windows, macOS or Linux.
- The .NET 10 runtime, installed automatically through the .NET Install Tool.

## Also for Visual Studio

The same diagrams in Visual Studio 2026: [C# Diagram (CSD) for Visual Studio](https://marketplace.visualstudio.com/items?itemName=ronaikovacs.csd-visualstudio).

## Privacy

- CSD runs entirely on your machine and sends **no telemetry**. Diagrams and code never leave your computer.
- The extension makes no network requests itself. The only download is the .NET runtime, fetched by Microsoft's .NET Install Tool if .NET 10 is missing.
- Your `.csd` and C# files are only parsed, never compiled or run, so CSD also works in untrusted folders. Files are written only where you choose.

## Feedback

Report problems and ideas on [GitHub](https://github.com/ronaikovacs/CSharpDiagram/issues).

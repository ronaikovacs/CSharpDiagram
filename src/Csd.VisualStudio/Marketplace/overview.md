# C# Diagram (CSD)

**Draw UML class diagrams in Visual Studio. Save them as plain C#.**

A `.csd` file is a C# file with type declarations and a few layout attributes. Visual Studio opens it as a diagram you can drag around. Every change you make in the diagram is written back into the C# text, so the file stays readable, diffable and easy to review.

![A class diagram in Visual Studio, dark theme](https://github.com/ronaikovacs/CSharpDiagram/raw/HEAD/src/Csd.VisualStudio/Marketplace/diagram-dark.png)

## Features

- **Edit as a diagram.** Drag boxes, add classes, interfaces, records and enums from the palette, add and edit members in a form, draw relationships with the connector handle.
- **The text is the source of truth.** Lines come from the code: a property of type `Customer` *is* the association. Open the same file as code at any time (**Open as Code**); the code view is coloured as C#; while the diagram is open, errors are underlined and listed in the Error List; undo works across both views.
- **Templates and qualifiers.** Edit type parameters and constraints, show them in UML's dashed box, and draw dictionaries and lookups as qualified associations with named qualifiers.
- **From code to diagram.** **Create .csd** from C# files, folders or projects, **Add to Diagram**, **Update from Code**, **Add Referenced Type**.
- **From diagram to code.** **Generate C# Skeleton…** writes one compilable `.cs` file per type.
- **Layout.** **Arrange All** and **Arrange Selection** lay boxes out in layers; line routes can be drawn by hand.
- **Export.** **Export as SVG** and **Export as Mermaid** (a `classDiagram` for GitHub and other Markdown).
- **Fits Visual Studio.** Light, dark and high contrast themes, settings under **Tools → Options → CSD**.

![The same diagram in the light theme](https://github.com/ronaikovacs/CSharpDiagram/raw/HEAD/src/Csd.VisualStudio/Marketplace/diagram-light.png)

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

1. Install the extension and make sure the **.NET 10 runtime** (or later) is installed. If it is missing, the diagram shows a link to the download.
2. Right-click C# files, a folder or a project in Solution Explorer and choose **Create .csd**, or add a file ending in `.csd`. It opens as a diagram.
3. Click **+ Class** in the palette, drag the box, right-click it for more.

The [wiki](https://github.com/ronaikovacs/CSharpDiagram/wiki) has a [10-minute tutorial](https://github.com/ronaikovacs/CSharpDiagram/wiki/Basic-Concept#your-first-diagram), the [syntax](https://github.com/ronaikovacs/CSharpDiagram/wiki/Syntax) with a picture for each concept, [how-tos](https://github.com/ronaikovacs/CSharpDiagram/wiki/Diagram-Editing), the [mouse and keyboard reference](https://github.com/ronaikovacs/CSharpDiagram/wiki/Shortcuts), [Visual Studio specifics](https://github.com/ronaikovacs/CSharpDiagram/wiki/File-Management#in-visual-studio) and [troubleshooting](https://github.com/ronaikovacs/CSharpDiagram/wiki/Problems-and-FAQ).

## Commands

| Command | Where |
|---|---|
| Create .csd, Add to Diagram | Solution Explorer right-click on C# files, folders or projects |
| Generate C# Skeleton… | Solution Explorer right-click on a `.csd`, the diagram's tab |
| Update from Code, Export as SVG, Export as Mermaid, Arrange All, Open as Code | the diagram's tab (right-click); export, Arrange All and Open as Code also on the diagram's background (right-click) |
| Reveal in Diagram | right-click in a `.csd` open as code |
| Add Referenced Type…, Arrange Selection | right-click in the diagram |
| Restart Engine | **Extensions → CSD** |

All commands except the diagram's own (Add Referenced Type…, Arrange Selection) are also under **Extensions → CSD** and in Feature Search (Ctrl+Q), where they apply.

## Requirements

- Visual Studio 2026 (version 18.0 or later), on Windows (x64 or Arm64). The C# colouring of the code view needs version 18.13 or later.
- The .NET 10 runtime or later.

## Also for VS Code

The same diagrams in VS Code: [C# Diagram (CSD) for VS Code](https://marketplace.visualstudio.com/items?itemName=ronaikovacs.csd-vscode). Both extensions share one version.

## Privacy

- CSD runs entirely on your machine and sends **no telemetry**. Diagrams and code never leave your computer.
- The extension makes no network requests. If .NET 10 is missing, it only shows a link to Microsoft's download page.
- Your `.csd` and C# files are only parsed, never built or run. Files are written only where you choose.

## Feedback

Report problems and ideas on [GitHub](https://github.com/ronaikovacs/CSharpDiagram/issues).

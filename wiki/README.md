# CSD — C# Diagram

**Draw UML class diagrams in VS Code or Visual Studio. Save them as plain C#.**

A `.csd` file is a C# file with type declarations and a few layout attributes. VS Code opens it as a diagram you can drag around. Every change you make in the diagram is written back into the C# text, so the file stays readable, diffable and easy to review.

![A diagram made with CSD](../examples/UmlDiagrams/UmlDiagrams.svg)

## Start here

| I want to… | Read |
|---|---|
| install the extension | [Installation](installation/README.md) (VS Code), [CSD in Visual Studio](visual-studio/README.md) |
| make my first diagram in 10 minutes | [Getting Started](getting-started/README.md) |
| find out how to do something in the diagram | [Working with Diagrams](editor/README.md) |
| look up a mouse or keyboard action | [Mouse and Keyboard](shortcuts/README.md) |
| turn existing C# code into a diagram | [Code and Diagrams](code-and-diagrams/README.md) |
| understand what is inside a `.csd` file | [CSD Files Explained](csd-files/README.md) |
| know why a line is (or isn't) drawn | [How Relationships Are Drawn](relationships/README.md) |
| look up an attribute | [Attribute Cheat Sheet](attributes/README.md) |
| use CSD in Visual Studio | [CSD in Visual Studio](visual-studio/README.md) |
| fix a problem | [Troubleshooting and FAQ](troubleshooting/README.md) |

## The idea in 30 seconds

```csharp
using Csd;

[Position(40, 40)]
public class Order
{
    public Customer Buyer { get; }               // ← drawn as a line to Customer
    [Composition]
    public List<OrderLine> Lines { get; }        // ← drawn as a filled diamond, multiplicity *
}

[Position(360, 40)]
public class Customer { public string Name { get; } }

[Position(40, 240)]
public class OrderLine { public int Quantity { get; } }
```

- **The model is C#.** Types and members are written as in C#, without method bodies.
- **The layout is attributes.** `[Position]`, `[Composition]` and friends say where boxes go and how lines look.
- **Lines come from the code.** A property of type `Customer` *is* the association. You never draw a line that the code doesn't back.
- **The text is the source of truth.** The diagram never stores anything else. Edit the text, and the diagram follows; drag a box, and one attribute changes.

## Where the details live

This guide is for learning and looking things up. The exact rules are in the specification: [csd-syntax.md](../docs/csd-syntax.md) for the file format.

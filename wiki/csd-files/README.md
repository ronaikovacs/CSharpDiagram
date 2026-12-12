[← CSD wiki](../README.md)

# CSD Files Explained

You never *have* to write a `.csd` by hand: the diagram writes it for you. But it's plain C#, and knowing how it works makes reviews and quick fixes easy. This page walks through one file from top to bottom.

## The example

```csharp
// 1 ── usings
using Csd;
using System.Collections.Generic;

// 2 ── settings for the whole diagram
[diagram: Version("0.2"), Title("Orders")]

// 3 ── namespace, as in C#
namespace Shop.Orders;

// 4 ── types, with layout attributes
[Position(40, 40)]
public class Order
{
    public Guid Id { get; }                     // a plain member line

    public Customer Buyer { get; }              // a line to Customer

    [Composition]
    public List<OrderLine> Lines { get; }       // a filled diamond, multiplicity *

    public void AddLine(Product product, int quantity);   // no body
}

[Position(380, 40)]
public class Customer
{
    public string Name { get; set; }
}

[Position(40, 260), Note("One line per product", 0, 90)]
public record OrderLine
{
    public Product Product { get; init; }
    public int Quantity { get; init; }
}

public class Product { }                        // no Position: placed automatically
```

## 1. Usings

`using Csd;` makes the diagram attributes (`Position`, `Note`, …) available by their short names. Other usings are only there so type names read naturally. The file is **never compiled**, so nothing needs to resolve.

## 2. File settings: `[diagram: …]`

Attributes with the `diagram:` target apply to the whole diagram. They go after the usings, before the first type.

| Attribute | Meaning |
|---|---|
| `Version("0.2")` | the format version (written by *Create .csd*) |
| `Title("Orders")` | the diagram title |
| `Include("Shop.Orders.*")` | which types *Update from Code* brings in |
| `Note("text", x, y)` | a free note at a fixed place |

## 3. The model is ordinary C#

Classes, interfaces, records, structs, enums and delegates are written as in C#, just **without bodies**:

| Write | Not |
|---|---|
| `public void AddLine(Product p);` | `public void AddLine(Product p) { … }` |
| `public string Name { get; set; }` | `public string Name { get; set; } = "";` |
| `public const int Max = 10;` | (constants keep their value) |

Pasting real code is fine: bodies are ignored with a warning, and the text stays as it is.

## 4. Layout is attributes on the types and members

| Attribute | On | Meaning |
|---|---|---|
| `[Position(40, 260)]` | type | top-left corner of the box |
| `[Size(300, 120)]` | type | a fixed box size |
| `[Composition]`, `[Aggregation]` | member | the kind of line for this member |
| `[NoEdge]` | member | list the member in the box instead of drawing a line |
| `[Note("text", x, y)]` | type or member | an attached note, (x, y) from the box's corner |
| `[Hide]` | type or member | keep it in the model, leave it off the picture |

A type **without** `Position` is placed automatically, and gets a `Position` only when you move it. So a file with no attributes at all is still a complete diagram.

## What the box shows

The member lines follow UML by default:

| C# | Box line |
|---|---|
| `public Guid Id { get; }` | `+ Id : Guid {readOnly}` |
| `private int _count;` | `- _count : int` |
| `protected abstract decimal Total();` | `# Total() : decimal` (in italics) |
| `public static Order Create();` | `+ Create() : Order` (underlined) |

`+` public, `-` private, `#` protected, `~` internal. Prefer C# style (`+ Guid Id { get; }`)? Set **Member style** in **Diagram Settings…**.

Notice that `Buyer` and `Lines` are **not** listed in `Order`'s box: they are drawn as lines. Why and when: [How Relationships Are Drawn](../relationships/README.md).

## Lines you have shaped by hand

When you drag a line on the canvas, CSD stores its route as three small attributes:

```csharp
[Composition, From(Side.Bottom), Draw(30, 120, 20), To(Side.Top)]
public List<OrderLine> Lines { get; }
```

- `From(Side.Bottom)` — the line leaves `Order` at the middle of its bottom edge.
- `Draw(30, 120, 20)` — down 30, then right 120, then down 20. Each number turns 90°; signs give the direction (+ right / down, − left / up).
- `To(Side.Top)` — it arrives at the top edge of `OrderLine`.

Because the route is **relative** to the box, it moves along when you move the box. For base types (where C# allows no attributes in the base list) the same attributes go on the deriving type, with the target as a type argument: `[From<Entity>(Side.Top), Draw<Entity>(40)]`.

You'll rarely write these yourself; it helps to recognise them in a diff.

## Next

- Every attribute on one page: [Attribute Cheat Sheet](../attributes/README.md).
- The precise rules: [csd-syntax.md](../../docs/csd-syntax.md).

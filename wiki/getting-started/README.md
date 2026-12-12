[← CSD wiki](../README.md)

# Getting Started

In about 10 minutes you build this small diagram from an empty file, and see how it is stored.

```
┌──────────────┐  + Buyer ┌──────────────┐
│    Order     │─────────>│   Customer   │
│ + Total      │          │ + Name       │
└──────────────┘          └──────────────┘
```

You need the extension installed ([Installation](../installation/README.md)).

## 1. Create an empty diagram

1. In the Explorer, create a new file named `Shop.csd`.
2. It opens as an empty diagram. At the top you see the **palette**: **+ Class**, **+ Interface**, **+ Enum**, **+ Other**.

## 2. Add a class

1. Click **+ Class**, then click on the diagram where the box should go.
2. Type the name `Order` and press `Enter`.

The box appears. Press `Ctrl+Z` once to see it disappear, and `Ctrl+Y` to bring it back: every change is one normal VS Code undo step.

## 3. Add a member

1. Hover over the box. A small **+** appears at its bottom edge. Click it.
2. In the member form, choose **Property**, name `Total`, type `decimal`. Press `Enter`.

To change it later, double-click the member line.

## 4. Add a second class and connect them

1. Add a class `Customer` to the right of `Order`, with a property `Name` of type `string`.
2. Hover over `Order`. A small **circle** appears on the right edge of its header: the **connector handle**.
3. Drag from the handle onto `Customer` and release.
4. The menu shows the kinds of line that are possible. Choose **Association**.
5. Name it `Buyer`, keep the multiplicity `1`, press `Enter`.

You now have a line with an arrow from `Order` to `Customer`. CSD did that by adding a property `Buyer` of type `Customer` to `Order`. That's the key idea: **every line is backed by code**.

## 5. Tidy up

- **Drag a box** to move it.
- **Drag a line** sideways to move it, or drag its end along a box edge.
- **Scroll** to pan, `Ctrl` + scroll to zoom, `Ctrl+0` to fit everything on screen.

## 6. Look at the text

Click **Open as Code** in the editor's title bar. You see something like:

```csharp
using Csd;

[Position(80, 60)]
public class Order
{
    public decimal Total { get; set; }
    public Customer Buyer { get; set; }
}

[Position(400, 60)]
public class Customer
{
    public string Name { get; set; }
}
```

This is the whole diagram. Change `Total` to `Amount` in the text, switch back to the diagram tab, and the box shows the new name.

## 7. Save and share

- `Ctrl+S` saves the `.csd`. Commit it like any source file.
- **Export as SVG** (editor title bar) writes a picture for docs or a wiki.

## Next steps

- Start from existing code instead of an empty file: [Code and Diagrams](../code-and-diagrams/README.md).
- All the things you can do on the canvas: [Working with Diagrams](../editor/README.md).
- Learn the file format: [CSD Files Explained](../csd-files/README.md).

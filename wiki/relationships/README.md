[← CSD wiki](../README.md)

# How Relationships Are Drawn

In CSD you don't draw lines that the code doesn't have. **Every line comes from the C#.** This page explains which code gives which line, so the diagram never surprises you.

## The one rule

A line is drawn only when **both types are declared in the same `.csd`** and neither is hidden.

`Guid`, `string` or a `Customer` that isn't in the file are just type names in the box: no box, no line.

## Which code gives which line

| C# in type `A` | Line | Looks like |
|---|---|---|
| `class A : B` | generalization (inheritance) | solid line, hollow triangle at `B` |
| `class A : IFoo` | realization (implements) | dashed line, hollow triangle at `IFoo` |
| property or field of type `B` | association | solid line, open arrow at `B` |
| same, with `[Aggregation]` | aggregation | hollow diamond at `A` |
| same, with `[Composition]` | composition | filled diamond at `A` |
| `class A { class B { } }` | nesting | solid line, ⊕ at `A` |
| method parameter or return type `B` | dependency (hidden by default) | dashed arrow to `B` |

## Multiplicity comes from the type

| Member type | Multiplicity shown at `B` |
|---|---|
| `B` | nothing (it means exactly one) |
| `B?` | `0..1` |
| `B[]`, `List<B>`, `IEnumerable<B>`, `IReadOnlyList<B>`, `HashSet<B>`, … | `*` |
| `Dictionary<K, B>` | `0..1`, with a small `key : K` box at `A` (a qualified association) |

So to say "an order has many lines", you write `List<OrderLine> Lines`, and the `*` follows. To change it on the canvas, double-click the multiplicity: CSD rewrites the type.

## Members drawn as lines aren't listed in the box

`public Customer Buyer { get; }` appears **only** as the line to `Customer`, with `+ Buyer` as the role name at the `Customer` end. It is not repeated inside `Order`'s box.

It goes back into the box when no line can be drawn: the target isn't in the file, the target is hidden, or the member has `[NoEdge]`.

## Dependencies ("uses")

A dependency is a dashed arrow for "A uses B somewhere in its signatures", e.g. `void Ship(Address to)`. They are **hidden by default**, because they quickly clutter a diagram.

To show them: **Diagram Settings…** → **Dependencies**, and pick the sources:

| Source | Example |
|---|---|
| Parameter | `void Add(Product p)` → `Product` |
| Return type | `Invoice Bill()` → `Invoice` |
| Constructor parameter | `Order(IClock clock)` → `IClock` (handy for dependency injection) |
| Generic constraint | `where T : IEntity` → `IEntity` |
| Base type argument | `: IRepository<Order>` → `Order` |
| Event type | `event EventHandler<Placed> OnPlaced` → `Placed` |

In the text you can also turn them on for one type or one method only, with `[ShowDependencies]` / `[HideDependencies]` on it (the nearest one wins).

## FAQ

**I added a property but no line appears.** Is the property's type declared in this `.csd`? Is either box hidden? Does the member have `[NoEdge]`?

**I want a property listed in the box, not as a line.** Right-click the line → **No Edge**.

**The line goes the wrong way round a box.** Drag its segments, or right-click → **Reset Route** to let CSD route it again.

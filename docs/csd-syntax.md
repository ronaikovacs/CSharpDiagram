# CSD — C# Diagram Syntax

> **Version 0.2** · This document describes version 0.2 of the `.csd` format (`[diagram: Version("0.2")]`). Version 0.1 files are still read; where 0.1 differs, the text says so.
> Status: draft. App-level decisions are in [app-decisions.md](app-decisions.md).

## Contents

1. [Purpose](#1-purpose)
2. [File structure](#2-file-structure)
3. [Model: supported C# subset](#3-model-supported-c-subset)
4. [Diagram attributes](#4-diagram-attributes)
5. [Edges](#5-edges)
6. [Conversion](#6-conversion)
7. [Complete example](#7-complete-example)
8. [Open questions](#8-open-questions)

---

## 1. Purpose

A `.csd` file describes one UML class diagram. It contains:

- **the model:** C# type and member declarations without implementation, and
- **the layout and diagram metadata:** positions, sizes, edge kinds, routing and notes, written as C# attributes.

Design goals:

1. **Readable as C#.** Anyone who knows C# can read a `.csd` file without learning a new language.
2. **Parsed by Roslyn.** No custom grammar is needed. A `.csd` file is syntactically valid C#; it is never compiled.
3. **Generated from C#.** Existing source code can be turned into a `.csd`, and an existing `.csd` can be updated from changed code without losing its metadata.
4. **Generates C# skeletons.** A `.csd` can produce compilable stub `.cs` files.
5. **Valid without metadata.** A `.csd` with no diagram attributes is still a complete diagram; everything missing falls back to defaults (auto-layout, derived edges).

Out of scope: method bodies, merging changes back into existing `.cs` files, and diagram types other than class diagrams.

---

## 2. File structure

```csharp
// 1. Using directives: Csd for the diagram attributes (4.1), others only to resolve type names for edges
using Csd;
using System.Collections.Generic;

// 2. Optional file-level diagram attributes
[diagram: Title("Orders"), Include("Shop.Orders.*")]

// 3. Namespace (file-scoped or block)
namespace Shop.Orders;

// 4. Type declarations with diagram attributes
[Position(40, 60)]
public class Order { ... }
```

- One `.csd` file is **one diagram** (one view). Several `.csd` files may describe overlapping parts of the same codebase.
- **Namespaces:** one file-scoped namespace, or any number of block namespaces (`namespace A { … } namespace B { … }`), as C# allows. Types may also be declared in the global namespace.
- **Partial types:** a type may be declared more than once with `partial`. The parts are merged into one box (3.1).
- **File-level attributes** use the target `diagram:`. As in C#, they must appear after the `using` directives and before the first namespace or type declaration. There may be several `[diagram: …]` lists.
  - Parsing note: Roslyn only keeps `assembly:` and `module:` lists at file level. A `[diagram: …]` list is attached to the declaration that follows it (the namespace, or the first type when there is none), without a syntax error. The tool therefore collects every attribute list with the target `diagram:` wherever it is attached, and treats it as file-level. A `[diagram: …]` list in any other place (e.g. on a member) produces a warning and is ignored.
- **Encoding:** UTF-8.

---

## 3. Model: supported C# subset

### 3.1 Types

| Declaration | Notes |
|---|---|
| `class` | `abstract`, `static`, `sealed` and `partial` are supported |
| `interface` | |
| `record` / `record struct` | Keyword kept; the primary constructor is expanded into a constructor and properties (3.5) |
| `struct` | |
| `enum` | Members are listed as UML literals, names only. Explicit values (`Draft = 1`) and the underlying type are kept in the text but not drawn |
| `delegate` | Box with the stereotype `«delegate»` and one member line, its `Invoke` signature |
| Nested types | Separate box with a nesting edge to the containing type (5.4) |
| Generics | Type parameters and constraints are kept |
| `partial` types | All parts in the `.csd` are merged into one box (see below) |

**Partial types.** The members of all parts are shown in one box, and diagram attributes may be placed on any part.

- If two parts set the same single-valued attribute (e.g. two `Position`), a warning is produced and the last one in file order wins.
- Generation from code (6.1) writes one merged declaration.
- When updating (6.2), existing members stay in the part where they are, and new members are added to the first part.

### 3.2 Members

| Member | Form in `.csd` |
|---|---|
| Field | `private int _count;` (no initializer; a `const` keeps its value: `public const int Max = 10;`) |
| Property | `public string Name { get; set; }` (accessors kept, no bodies or initializers) |
| Method | `public void Foo(int x);` (no body) |
| Constructor | `public Order(Guid id);` |
| Event | `public event EventHandler Changed;` |
| Indexer | `public T this[int i] { get; }` |
| Operator | `public static Money operator +(Money a, Money b);`, `public static implicit operator decimal(Money m);` (no body; shown like a static method) |
| Delegate | `public delegate void OrderHandler(Order order);` (a type, see 3.1) |

- **Expected diagnostics.** Bodiless members raise Roslyn diagnostics (e.g. CS0501). These are expected and ignored. Only **syntax** errors that break the tree are reported to the user.
- **Implementation.** A method or accessor body, an expression body, or a field or property initializer (not the value of a `const`) in a `.csd` produces a **warning** and is ignored by the diagram. The text is left as it is, so pasting real code into a `.csd` works. Skeleton generation (6.3) keeps such bodies as written.
- **One variable per declaration.** A field or field-like event declares one variable: `private int _x, _y;` is an **error** (CSD0015); write `private int _x;` and `private int _y;`. The diagram still shows both. A diagram edit that touches one of them first splits the declaration into one per variable, each with a copy of the attributes (D-173).
- **Doc comments.** XML doc comments (`///`) are part of the model. They are kept in the `.csd` and shown as tooltips on the canvas.

### 3.3 Modifiers → UML

| C# | UML |
|---|---|
| `public` | `+` |
| `private` | `-` |
| `protected` | `#` |
| `internal` | `~` |
| `protected internal`, `private protected` | `#` (both shown as protected, the closest UML visibility) |
| `static` | underlined |
| `abstract` | italic |
Interface members are public: they are written without an access modifier (`public` is allowed). `private`, `protected` or `internal` on an interface member is an **error** (CSD0016); the diagram shows the member as written. *Edit Member…* on the diagram rewrites it without the keyword (D-174).

### 3.4 Real C# attributes

When a `.csd` is generated from code, all real C# attributes are **dropped**; they are not shown as UML stereotypes. Any attribute that is not a diagram attribute (4.1) and is written into a `.csd` by hand is kept in the text but ignored by the diagram.

### 3.5 Records and primary constructors

A `.csd` contains no primary constructors. When a `.csd` is generated from code (6.1):

- A `record`, `record class` or `record struct` keeps its keyword, so the record kind is not lost. Its box header shows `«record»` or `«record struct»` (3.7).
- A primary constructor becomes an ordinary constructor declaration.
- For records, each primary constructor parameter also becomes a public property with `{ get; init; }` (`{ get; set; }` for a non-`readonly` `record struct`), as the compiler would generate it.
- For classes and structs with a primary constructor (C# 12), the parameters do **not** become properties. Only the constructor is written.

```csharp
// Code
public record OrderLine(Product Product, int Quantity);

// .csd
public record OrderLine
{
    public Product Product { get; init; }
    public int Quantity { get; init; }

    public OrderLine(Product Product, int Quantity);
}
```

Because the properties are ordinary members, all member attributes (`Composition`, `NoEdge`, `Note`, …) are placed on them as on any other property. A primary constructor written into a `.csd` by hand is read as if it had been expanded this way.

Skeleton generation (6.3) writes a record back in positional form (`record OrderLine(Product Product, int Quantity);`) when its constructor parameters match its `init` properties exactly in name, type and order, and it has no other members. Otherwise it writes the expanded form.

### 3.6 Member display

How members are written inside a box is set for the whole file with `[diagram: MemberStyle(…)]`. The default is UML style.

| Member | UML style (`MemberStyleKind.Uml`, default) | C# style (`MemberStyleKind.CSharp`) |
|---|---|---|
| Field | `- _count : int` | `- int _count` |
| Property | `+ Name : string`; get-only: `+ Id : Guid {readOnly}` | `+ string Name { get; set; }` |
| Method | `+ AddLine(product : Product, qty : int)`; with a return type: `- CalculateTotal() : decimal` | `+ void AddLine(Product product, int qty)` |
| Constructor | `+ Order(id : Guid)` | `+ Order(Guid id)` |
| Event | `+ «event» Changed : EventHandler` | `+ event EventHandler Changed` |
| Indexer | `+ this[i : int] : T` | `+ T this[int i] { get; }` |
| Operator | `+ operator +(a : Money, b : Money) : Money` | `+ Money operator +(Money a, Money b)` |
| Enum literal | `Draft` | `Draft` |

In both styles, visibility is shown as a UML symbol (3.3), `static` members are underlined and `abstract` members are italic. In UML style, a `void` return type is not shown. An explicit interface implementation is shown without its interface: `void ILogger.Log(string m)` is drawn as `- Log(m : string)` (the same for role names).

**Members shown as edges are not listed in the box.** A field or property whose association edge (4.3, 5.1) is drawn appears only as that edge, never also as a line in its declaring type's box. It is listed in the box when no edge is drawn for it: with `NoEdge`, when its type is not declared in the `.csd`, or when the target type is hidden. A box with no fields or properties left to list has no attributes compartment.

### 3.7 Box header

The header shows the type kind as a standard UML stereotype above the type name:

| Type | Stereotype |
|---|---|
| `class` | none (`abstract` classes: name in italics; `static` classes: name underlined) |
| `interface` | `«interface»` |
| `enum` | `«enumeration»` |
| `struct` | `«struct»` |
| `record`, `record class` | `«record»` |
| `record struct` | `«record struct»` |
| `delegate` | `«delegate»` |

- Generic types show their type parameters after the name, e.g. `Repository<T>`, without constraints.
- **Template boxes.** With `[diagram: ShowTemplateBoxes]` (4.2) they are drawn as UML does instead: the name alone in the header, and a dashed box over the top right corner with one line per type parameter and its constraints as written (`T : class, IEntity`). `Position` and `Size` still describe the type's box without it. Lines end on the type's box, never on the dashed one; it covers only the edge of the header and the right part of the top side, so lines the tool places reach the top left of it. Lines, unpositioned boxes and *Arrange* keep clear of it.
- Visibility symbols are added only with `[diagram: ShowTypeVisibility]` (4.2).
- Nested types follow the naming rules in 5.4.

---

## 4. Diagram attributes

### 4.1 Conventions

**Naming**

- All diagram attributes and their enums live in the namespace **`Csd`**. They are PascalCase and have no prefix: `Hide`, `Position`, `Draw`, `Side`, …
- They can be written in two ways:
  - **Unqualified**, `[Hide]`, when the file contains `using Csd;`. This is the usual form, and the form tools write. Tools add `using Csd;` to every `.csd` they create.
  - **Qualified**, `[Csd.Hide]`, which works with or without the `using`. Aliases also work, e.g. `using D = Csd;` and `[D.Hide]`.
- An unqualified name is a diagram attribute only if the file has `using Csd;` and the name is one of those in 4.2. Without the `using`, `[Hide]` is an ordinary attribute and is ignored (3.4).
- **Name clashes.** If the model itself declares a type with the same name as a diagram attribute (e.g. `class Note` or `class Color`), the unqualified name in an attribute position still means the diagram attribute for the tool, but an IDE would resolve it to the model type. To keep the file clear, tools write the qualified form (`[Csd.Note(…)]`) for such names in that file, and the editor shows an info message on unqualified uses. A hand-written ordinary attribute with the same name as a diagram attribute must be written with its own namespace, e.g. `[MyLib.Label]`.
- Any attribute qualified with `Csd.` that is not listed in 4.2 produces a warning.
- As in C#, the `Attribute` suffix is optional: `[PositionAttribute(…)]` is the same as `[Position(…)]`. Tools always write the short form.
- Attributes without arguments are written without parentheses: `[Hide]`.
- In this document, all examples assume `using Csd;`.

**Coordinates**

Coordinates are in diagram units (px at 100 % zoom).

- **Absolute**, with the origin at the top-left of the canvas: box positions (`Position`) and free notes (file-level `Note`).
- **Relative**, so they move along with what they belong to:
  - `Draw`: segment lengths, starting at the edge's `From` anchor (4.6, 4.7).
  - `Label`: offset from the midpoint of its edge (halfway along the edge's path).
  - `Note` on a type or member: offset from the top-left corner of the type's box (for a member, the box of its declaring type).

**Type references**

- Type-level edge attributes name their target as a type argument (`Draw<IAuditable>`) or, for C# < 11, as a string. In the string form, use `nameof(…)` where possible, so the reference survives renames in the editor (4.4).

**Attribute library**

- A small attribute library (source file or NuGet package) defines the namespace `Csd` with all attribute classes and the enums `DependencySource`, `MemberStyleKind` and `Side`.
- Opening a `.csd` in an IDE together with it gives IntelliSense and argument checking. The `.csd` itself never references it, and the tool does not need it to read a file.

### 4.2 Attribute reference

**Applies to:**

- *File* — inside `[diagram: …]`
- *Type* — on a class, interface, record, struct, enum or delegate
- *Member* — on a field or property (the members that create association edges), unless noted otherwise
- *Method* — on a method, constructor or indexer
- *Parameter* — on a parameter of a method, constructor or indexer

#### File

These can only be used inside `[diagram: …]`.

| Attribute | Signature | What it does |
|---|---|---|
| `Version` | `Version(string version)` | Declares the format version, `"0.1"` or `"0.2"`. Optional: a file without it is read as the latest version. *Create .csd* writes it (6.1); edits never add or change it. |
| `Title` | `Title(string title)` | Sets the diagram title. |
| `Include` | `Include(params string[] patterns)` | Selects the types taken from code when generating or updating (`Ns.*`, `Ns.Type`). |
| `Exclude` | `Exclude(params string[] patterns)` | Leaves out types matched by `Include`. |
| `Canvas` | `Canvas(int width, int height)` | Sets the canvas size. |
| `MemberStyle` | `MemberStyle(MemberStyleKind style)` | Sets how members are written in boxes: `MemberStyleKind.Uml` (default) or `MemberStyleKind.CSharp` (3.6). |
| `ShowTypeVisibility` | `ShowTypeVisibility` | Shows the UML visibility symbol (3.3) in the box header of every type, nested types included, e.g. `+ Order`, `- Snapshot`. Default: not shown. |
| `ShowTemplateBoxes` | `ShowTemplateBoxes` | Draws the type parameters of every generic type in a dashed box at its top right corner, with their constraints (3.7). Default: in the name, `Repository<T>`. |

#### Boxes and notes

| Attribute | Applies to | Signature | What it does |
|---|---|---|---|
| `Position` | Type | `Position(int x, int y)` | Sets the top-left corner of the type's box. |
| `Size` | Type | `Size(int width, int height)` | Sets the box size (default: fit to content). A box whose qualifiers do not fit is drawn larger (5.1). |
| `Collapsed` | Type | `Collapsed` | Shows only the box header, without members. |
| `Color` | Type | `Color(string color)` | Sets the box fill color: hex `"#rrggbb"` or `"#rrggbbaa"` (with alpha), or a CSS color name such as `"moccasin"`. An invalid color produces a warning. Edges have no style attributes; they always use the default style. |
| `Note` | File, Type, Member (any) | `Note(string text, int x, int y)` | Places a note. At file level, the note stands free at the absolute position (x, y). On a type or member, (x, y) is relative to the type's box (4.1), and the note is connected to that type or member by a dashed line. For a member drawn as an edge (3.6), the line goes to the edge's role name. Repeatable. |

#### Visibility and dependencies (hierarchical, 4.5)

| Attribute | Applies to | Signature | What it does |
|---|---|---|---|
| `Hide` | Type, Member (any) | `Hide` | Hides the element and everything inside it (members, nested types), together with their edges. The element stays in the model. |
| `Show` | Type, Member (any) | `Show` | Shows the element although an enclosing element is hidden with `Hide`. |
| `ShowDependencies` | File, Type, Method, Parameter | `ShowDependencies(DependencySource sources = DependencySource.All)` | Shows dependency edges from the given sources within its scope. Sources can be combined with `\|` (5.3). |
| `HideDependencies` | File, Type, Method, Parameter | `HideDependencies(DependencySource sources = DependencySource.All)` | Hides dependency edges from the given sources within its scope. Sources can be combined with `\|` (5.3). |

#### Member edges and nesting edges

| Attribute | Applies to | Signature | What it does |
|---|---|---|---|
| `Association` | Member | `Association` | Makes the member's edge a plain association. This is already the default, so it is only needed for explicitness. (0.1: `Association(string multiplicity = null, string ownerMultiplicity = null)`, see 4.3.) |
| `Aggregation` | Member | `Aggregation` (0.1: with the arguments of `Association`) | Makes the member's edge an aggregation (hollow diamond at the owning type). |
| `Composition` | Member | `Composition` (0.1: with the arguments of `Association`) | Makes the member's edge a composition (filled diamond at the owning type). |
| `NoEdge` | Member | `NoEdge` | Draws no edge for the member; it is listed in the box instead (3.6). On a nested type it has no effect: a shown nested type always has its nesting edge (5.4, warning CSD0105). |
| `Qualifier` | Member | `Qualifier(params string[] names)` | Names the qualifiers of a qualified association (5.1): `[Qualifier("sku")] Dictionary<string, Product>` is drawn with `sku : string`. One name per part of the key; the names are different C# identifiers. The parts of a tuple key are better named in the type itself. |
| `Label` | Member | `Label(int x, int y)` (0.1: `Label(string text, int x, int y)`) | Moves the member edge's role name (default: at the member type's end). (x, y) is relative to the edge's midpoint (4.1). The text is always the member name; in 0.1 the `text` argument overrides it. |
| `Draw` | Member, nested type | `Draw(params int[] path)` | Sets the route of the member's edge as a relative path, starting at its `From` anchor, which is required. On a nested type: the route of its nesting edge (4.7, 5.4). |
| `From` | Member, nested type | `From(Side side, double position = 0.5)` | Fixes where the edge meets the box at its source end (4.6). |
| `To` | Member, nested type | `To(Side side, double position = 0.5)` | Fixes where the edge meets the box at its target end (4.6). |

#### Type-level edges (generalization, realization, dependency)

Placed on the deriving or depending type. Each has a generic form (preferred, C# 11+) and a string form (C# < 11); see 4.4.

| Attribute | Applies to | Signature | What it does |
|---|---|---|---|
| `Draw<T>` | Type | `Draw<TTarget>(params int[] path)`<br>`Draw(string target, params int[] path)` | Sets the route of the edge from this type to the target as a relative path, starting at its `From<TTarget>` anchor, which is required (4.7). Repeatable: one per target. |
| `From<T>` | Type | `From<TTarget>(Side side, double position = 0.5)`<br>`From(string target, Side side, double position = 0.5)` | Fixes where the edge to the target leaves this type's box (4.6). Repeatable: one per target. |
| `To<T>` | Type | `To<TTarget>(Side side, double position = 0.5)`<br>`To(string target, Side side, double position = 0.5)` | Fixes where the edge meets the target's box (4.6). Repeatable: one per target. |

### 4.3 Member edge rules

Everything about a member's edge except its kind comes from the model:

| Part of the edge | Taken from |
|---|---|
| Source end | The type that declares the member |
| Target end | The member's type, unwrapped as in 5.1 (`T?`, arrays, collections → `T`) |
| Role name | The member name with its visibility symbol (3.3), e.g. `- _button`, shown at the target end. `static` members are underlined. Since the member is not listed in the box (3.6), the role name is where it appears |
| Target multiplicity | The member's type (5.1): `0..1` or `*`; `1` is the default and is not shown (D-186) |
| Owner multiplicity | Not shown |
| Kind | Association, unless `Aggregation` or `Composition` is given |

Rules:

- A member may carry at most one of `Association`, `Aggregation`, `Composition` and `NoEdge`.
- Format 0.1 only: the optional arguments override what the model cannot express precisely. In 0.2 they give warning CSD0014 and are ignored, as is the text of `Label`.
  - `multiplicity` replaces the derived target multiplicity, e.g. `"1..*"` for a list that is never empty. It is shown as written, `"1"` included.
  - `ownerMultiplicity` adds a multiplicity at the owning type's end, e.g. `"1"`.
  - `null` keeps the derived value.

  Examples: `[Composition]`, `[Composition("1..*")]`, `[Aggregation(ownerMultiplicity: "0..1")]`.
- The member's name and type are the only source of the role name and the multiplicity (0.2). In 0.1 files the multiplicity arguments and the text of `Label` are secondary: the diagram view never writes them. Changing a multiplicity there rewrites the type and removes the multiplicity arguments; renaming a member rewrites the name and a `Label` text with it.
- `Draw`, `From`, `To` and `Label` on a member with `NoEdge` (or on a member that creates no edge) produce a warning and are ignored.

### 4.4 Type-level edges (base types and dependencies)

C# does not allow attributes inside a base list, so `class Order : [Draw(…)] IAggregateRoot` is not valid. The metadata for an edge to a base class or an implemented interface is therefore placed on the **implementing (deriving) type**, never on the base type. An edge belongs to the pair, and a base type can have many implementers, each with its own route.

Each target can have its own attribute, and the target can be given in two equivalent forms.

#### Generic form (preferred, C# 11+)

The target is the attribute's type argument:

```csharp
[Position(40, 60)]
[From<EntityBase>(Side.Top), Draw<EntityBase>(40)]                          // generalization edge to the base class
[From<IRepository<Order>>(Side.Bottom), Draw<IRepository<Order>>(30, 80)]   // realization edge to IRepository<Order>
[From<IAuditable>(Side.Right), Draw<IAuditable>(50, 60, 20)]                // realization edge to IAuditable
public class OrderRepository : EntityBase, IRepository<Order>, IAuditable
{
}
```

- The type argument is a real type, so generic base types need no special handling: `Draw<IRepository<Order>>` and `Draw<IRepository<Customer>>` are distinct.
- Type parameters of the declaring type may be used, e.g. `[Draw<IRepository<T>>(…)]` on `class Repo<T> : IRepository<T>`. A compiler would reject this (CS8968), but `.csd` files are never compiled. Like CS0501 (3.2), this diagnostic is expected and ignored.
- Generic attributes need C# 11 or later. The tool always parses `.csd` files with `LanguageVersion.Latest`.

#### String form (for C# < 11)

For editors or tooling limited to older C# versions, the target is the first argument, `target`:

```csharp
[From(nameof(EntityBase), Side.Top), Draw(nameof(EntityBase), 40)]
[From("IRepository<Order>", Side.Bottom), Draw("IRepository<Order>", 30, 80)]
[From(nameof(IAuditable), Side.Right), Draw(nameof(IAuditable), 50, 60, 20)]
public class OrderRepository : EntityBase, IRepository<Order>, IAuditable
{
}
```

- For a non-generic type, use `nameof(…)`, e.g. `nameof(IAuditable)`.
- For a generic type, use a string with the type as written in the base list, e.g. `"IRepository<Order>"`. `nameof` cannot express constructed generic types. The string is parsed as a C# type.
- The type-level string form and the member form `Draw(params int[] path)` share a name but do not conflict: they are told apart by the type of the first argument (string vs. `int`). This also holds on a nested type, where both can appear: the string form routes a base-type or dependency edge, the other form routes the nesting edge (5.4).

#### Rules for both forms

- **Matching.** The target must match a type in this type's base list or one of its dependency targets (5.3). Types are compared structurally, so whitespace and formatting do not matter. Names are resolved through the file's `using` directives (aliases included) and the enclosing namespaces, so different spellings of the same type match, e.g. `Shop.Data.IRepository<Order>` and `IRepository<Order>`. Names that cannot be resolved are compared as written.
- **Dependencies.** For a dependency target, the attributes address the **dependency edge** from this type to the target. There is at most one type-level edge per target: a dependency edge is never drawn where a generalization or realization edge exists.
- **Unknown targets.** A target that matches no base type and no dependency target produces a warning, and the attribute is ignored. An attribute whose dependency edge is currently hidden is kept, so the route comes back when the dependency is shown again.
- **Duplicates.** At most one `Draw` per target, across both forms. A duplicate produces a warning, and the last one wins. The same applies to `From` and `To`.
- **Default.** A type-level edge without a `Draw` is auto-routed.
- **Updating from code (6.2).** The tool keeps the form already used. New attributes are written in the generic form, unless the string form is chosen in the app settings (see [app-decisions.md](app-decisions.md)). This is not part of the `.csd` syntax. An attribute whose target is no longer a base type or a dependency target is removed.
- **Extensions.** Any further per-edge metadata for type-level edges follows the same pattern, in both forms: `X<TTarget>(…)` or `X(string target, …)`.

### 4.5 Hierarchical settings

Settings that switch something on or off are **hierarchical**. A setting applies to the element it is placed on and to everything inside it. Any element inside can override it, and the **nearest** explicit setting wins.

The hierarchy, from outermost to innermost:

1. File (`[diagram: …]`)
2. Type
3. Nested type (any depth, each level inside the previous one)
4. Member (field, property, method, constructor, indexer, event)
5. Parameter

| Setting | Attributes | Levels | Default |
|---|---|---|---|
| Visibility | `Hide` / `Show` | Type, nested type, member | Shown |
| Dependencies | `ShowDependencies` / `HideDependencies` | File, type, nested type, method, parameter | Hidden |

- Attributes that describe a single box or edge (`Position`, `Size`, `Color`, `Collapsed`, `Draw`, `From`, `To`, `Label`, the edge kinds, …) are **not** hierarchical. They apply only to the element they are placed on.
- Any switch added later is hierarchical by default and follows the same rules, unless it is defined as file-only. `ShowTypeVisibility`, `ShowTemplateBoxes` and `MemberStyle` are file-only: they apply to the whole diagram and cannot be overridden per type.

#### Visibility

- `Hide` on a type hides its box, all its members and all its nested types, with all their edges.
- Generalization, realization and nesting edges have no attribute of their own that hides them: they are hidden only when the type at either end is hidden.
- `Show` on a nested type inside a hidden type shows that nested type again, together with its own members and nested types, unless they are hidden themselves. The hidden container stays hidden, so the nested type is drawn without a nesting edge (5.4).
- `Show` on a member of a hidden type has nothing to be drawn in. It produces a warning and is ignored.
- `Show` where nothing is hidden is allowed but has no effect.
- A hidden element is still part of the model: it is kept when updating from code (6.2) and written by skeleton generation (6.3).

```csharp
[Hide]                              // Order and everything in it is hidden ...
public class Order
{
    public Guid Id { get; }         // hidden (inherited)

    [Show, Position(40, 300)]       // ... except OrderState, which is drawn as "Order.OrderState"
    public enum OrderState { Draft, Placed, Shipped }

    private class Snapshot { }      // hidden (inherited)
}
```

### 4.6 Edge anchors

By default, the router chooses where an edge meets a box. `From` and `To` fix that point instead:

- `side` is `Side.Top`, `Side.Right`, `Side.Bottom` or `Side.Left`.
- `position` is the point along that side, from `0.0` (left or top end) to `1.0` (right or bottom end). Default: `0.5`, the middle. A value outside 0–1 produces a warning and is clamped.
- The anchor point is in **whole units**: the point at `position` is rounded to the nearest whole unit along the side (halves away from zero). Box sizes are whole units too (diagram-contract 8), so a `Draw` path (4.7), whose numbers are whole, puts every bend on whole units, and lines from different boxes that run along one path have exactly the same coordinates.

Which end is which:

| Edge | `From` end | `To` end | Placed on |
|---|---|---|---|
| Member edge (association, aggregation, composition) | Declaring type | Member type | The member |
| Nesting edge | Containing type (⊕) | Nested type | The nested type |
| Generalization, realization, dependency | This type | `TTarget` | The deriving / depending type, with a target (4.4) |

```csharp
[From<IAggregateRoot>(Side.Bottom, 0.25), To<IAggregateRoot>(Side.Top)]
public class Order : IAggregateRoot
{
    [Composition, From(Side.Right), To(Side.Left, 0.3)]
    public IReadOnlyList<OrderLine> Lines { get; }
}
```

`From` is also where a `Draw` route starts (4.7).

As with `Draw` (4.4), the target and non-target forms are told apart by the type of the first argument (string or type argument vs. `Side`).

### 4.7 Edge routing (`Draw`)

`Draw` describes an edge's route as a **relative path**: a list of segment lengths, starting at the edge's `From` anchor (4.6), instead of absolute waypoints. The route therefore moves along when the source box is moved. Routes are **orthogonal**: every segment is horizontal or vertical.

```csharp
[Composition, From(Side.Right), Draw(40, -60, 30)]
public IReadOnlyList<OrderLine> Lines { get; }
```

This edge leaves the declaring type's box in the middle of its right side and runs 40 units to the right, then 60 units up, then 30 units to the right. From there it is connected to the target box.

#### Start

- The route starts at the **`From` anchor** (4.6): the side and the point on it. `Draw` itself says nothing about the start, so the start is defined in one place only.
- The source box is the declaring type for member edges, the containing type for nesting edges, and this type for type-level edges.
- `Draw` needs a `From` for the same edge. A `Draw` without one produces a warning and is ignored; the edge is then routed automatically. Tools always write both.

#### Path

`Draw(params int[] path)`: a list of whole numbers, one per segment. Segments **alternate** between the two axes, so there is a 90° turn between every two numbers.

- The **first** segment runs straight out of the `From` side. Its number is its length and is always positive: the side already gives its direction, so it has no sign.
- Every **further** number is a signed offset along screen axes, at right angles to the segment before it. On a horizontal segment, positive means right and negative means left. On a vertical segment, positive means down and negative means up (y grows downwards, 4.1).
- Each further number is independent of the others: the direction of a segment never depends on the segments before it.

| Attributes | Route |
|---|---|
| `From(Side.Right), Draw(40)` | right 40 |
| `From(Side.Left), Draw(40)` | left 40 |
| `From(Side.Right), Draw(40, -60, 30)` | right 40, up 60, right 30 |
| `From(Side.Top), Draw(20, 760)` | up 20, right 760 |
| `From(Side.Bottom), Draw(30, -80, 20)` | down 30, left 80, down 20 |
| `From(Side.Right), Draw(40, 30, -60)` | right 40, down 30, left 60 (passes back below the source box) |

Invalid paths:

- `Draw` without numbers, or with a first number that is zero or negative, produces a warning and is ignored. To fix only where an edge starts, use `From` alone.
- A zero among the further numbers is allowed but redundant: it is read as written (two segments on the same axis in a row) and removed the next time the editor writes the route (canonical form, below).

#### End

- After the last segment, the route is completed automatically with orthogonal segments to the edge's **`To` end**: the anchor set with `To`, or one chosen by the router.
- The path does not need to reach the target box exactly, so moving the target box never breaks the edge. Only the automatic final segments change.
- If the path ends in front of the `To` end and in line with it (within one unit), and nothing is in the way, the completion is one straight segment into the box, even when it is shorter than the router's usual approach.

#### Canonical form

When the editor writes a route (after the user has drawn or changed it on the canvas), it normalizes it, so the same line always produces the same text. Hand-written routes are read as written; they are normalized only when the editor rewrites them.

| Rule | Example |
|---|---|
| **Tiny jogs.** A further number whose absolute value is below the jog threshold (app setting) counts as zero. | `40, 2, 30` → `40, 0, 30` |
| **Zero segments.** A zero is removed, and its two neighbours, which lie on the same axis, are added together. This removes 0° turns (straight on) and 180° turns (back on the same line). A zero at the end is dropped. Repeated until no zero is left. | `40, 0, 30` → `70`; `40, 0, -10` → `30` |
| **Minimum stub.** The first number is at least the minimum stub length (app setting), so the edge never runs back into its own box. | `40, 0, -35` → `5` → `10`; `40, 0, -50` → `-10` → `10` |
| **Tail.** The path ends at the last bend the router would not produce itself. The final segments to the target stay automatic. | |
| **Automatic route.** If no numbers are left, `Draw` is removed. `From` is kept, so the start stays where the user put it. | `From(Side.Right), Draw(40)`, when the router would draw the same → `From(Side.Right)` |
| **Grid.** All numbers are whole units, measured from the anchor point (4.6). If a grid is set, bends are snapped to grid points, except a coordinate a bend shares with the drawn end: the end stays on the target box in whole units and the segments into it keep its line, so lines drawn into one anchor share their last segment. | |

The jog threshold and minimum stub length are app settings (see [app-decisions.md](app-decisions.md)), not part of the `.csd` syntax.

---

## 5. Edges

### 5.1 Derived edges

Edges are derived from the model. An edge is drawn only when **both ends are declared in the same `.csd`** and not hidden.

Types that are referenced but not declared in the `.csd` (e.g. `Guid`, or `Customer` from another namespace) appear only as type names in member lines: no box and no edge. A later version of the editor will offer a "pull in" action that adds such a type's declaration from code (after v1).

| C# | Edge | Default multiplicity |
|---|---|---|
| `class A : B` | Generalization | — |
| `class A : IFoo` | Realization | — |
| `class A { class B { } }` | Nesting (5.4) | — |
| Field or property of type `T` | Association | `1` |
| Type `T?` | Association | `0..1` |
| `T[]`, `IEnumerable<T>`, `ICollection<T>`, `IList<T>`, `List<T>`, `IReadOnly*<T>`, `HashSet<T>` … | Association | `*` |
| `Dictionary<K, V>`, `IDictionary<K, V>`, `IReadOnlyDictionary<K, V>`, `SortedDictionary<K, V>`, `SortedList<K, V>`, `ConcurrentDictionary<K, V>`, `FrozenDictionary<K, V>`, `IImmutableDictionary<K, V>`, `ImmutableDictionary<K, V>`, `ImmutableSortedDictionary<K, V>` | Qualified association to `V`, with the qualifier `key : K` at the owner's end | `0..1` (`*` if `V` is a collection) |
| `ILookup<K, V>` | Qualified association to `V`, as for a dictionary | `*` |
| Event of type `T` | No association; dependency source `EventType` (5.3) | — |
| Method parameter, return type, … | Dependency, hidden by default (5.3) | — |

For associations, the multiplicity is the one at the member type's end; a derived `1` is not drawn (D-186). A plain association is drawn with an open arrow head at the member type's end, showing that the owner refers to it (D-185); aggregation and composition show only their diamond at the owner's end. Ends, role name and kind are described in 4.3.

**Bindings.** The line to a generic base type has a label with the type arguments it is given: `class OrderRepository : Repository<Order>` is drawn with `«bind» T → Order` on its line to `Repository<T>`. With several, `«bind»` stands on a line of its own and each parameter on the next ones, in the order of the declaration: `«bind»`, `TKey → string`, `TValue → Order` (the Mermaid export writes them on one line, separated by commas). A parameter passed on under its own name is left out, so `class Repository<T> : IRepository<T>` has no label and `class OrderMap<TKey> : Map<TKey, Order>` only `«bind» TValue → Order`. The label stands beside the line, where it covers no box, note or other label if there is such a place; its position is not stored.

**Qualified associations.** The qualifier is drawn as a small box on the owner's side of the edge, containing one line per qualifier, `name : type` (types as written). `V` is unwrapped as in the other rows, e.g. `Dictionary<string, List<OrderLine>>` → `OrderLine`, multiplicity `*`. `K` does not create an edge of its own. `Aggregation`, `Composition` and the multiplicity overrides (4.3) work as for other associations.

- **One qualifier.** The key type is the qualifier's type. Its name comes from `Qualifier` (4.2), otherwise it is `key`: `key : string`.
- **Several qualifiers.** A tuple key gives one qualifier per part, with the names written in the tuple: `Dictionary<(string idA, int idB), Order>` is drawn with the lines `idA : string` and `idB : int`. A part without a name takes its name from `Qualifier`, by position, otherwise it is `Item1`, `Item2`, … as in C#. A name in the tuple wins over the attribute.
- Any other key type, a record for example, is one qualifier; it is not split.
- **Room for the qualifiers.** Qualifiers of one box do not overlap: if they do not fit beside each other on a side, the box is drawn longer (left, right) or wider (top, bottom), to the right and down from its position. This also applies to a box with a `Size`; the attribute in the file does not change. Only ends that are written very close together with `From` can still overlap: the box then gets room to move them apart.
- **Warnings.** `Qualifier` on a member whose type has no key (CSD0106), and a number of names that differs from the number of parts, a name that differs from the one in the tuple, or one that another part of the tuple has (CSD0107). The attribute, or the name, is ignored. A name that is no identifier, or given twice, is an invalid argument (4.1).

### 5.2 Overrides

`Aggregation` and `Composition` change the kind of a member's edge from the default association. Their optional arguments, like those of `Association`, override the multiplicities (4.3). `NoEdge` suppresses the edge entirely.

### 5.3 Dependencies

A dependency (dashed arrow) from type `A` to type `B` is derived when `A`'s declarations refer to `B` other than through a member's association or a base type. Dependencies are **hidden by default**.

#### Sources

The places a dependency can come from are listed in `DependencySource`, a flags enum. Values can be combined with `|`, and `DependencySource.All` stands for all of them.

| Value | Source | Example → target |
|---|---|---|
| `Parameter` | Parameter types of methods and indexers | `void Add(Product p)` → `Product` |
| `ReturnType` | Return types of methods and indexers | `Task<Invoice> Bill()` → `Invoice` |
| `ConstructorParameter` | Parameter types of constructors (typical for dependency injection) | `Order(IClock clock)` → `IClock` |
| `GenericConstraint` | Types in `where` constraints of the type or its methods | `where T : IEntity` → `IEntity` |
| `BaseTypeArgument` | Type arguments of base types | `: IRepository<Order>` → `Order` |
| `EventType` | Delegate types of events and their type arguments | `event EventHandler<OrderPlaced> Placed` → `OrderPlaced` |

- The list is complete. Other references to a type, such as `cref`s in doc comments, default parameter values or `typeof` expressions, never create a dependency.
- Operators count as methods. An indexer's parameter types are `Parameter` sources and its type is a `ReturnType` source.
- For a delegate, its signature counts as one method: its parameter types are `Parameter` sources and its return type is a `ReturnType` source.
- Field and property types are never dependency sources, including members marked `NoEdge`: `NoEdge` means no edge at all for that member.
- Types are unwrapped as in 5.1 (`T?`, arrays, collections → `T`). For other generic types, the type itself and each type argument count, e.g. `Task<Invoice>` refers to both `Task` and `Invoice`.

#### Showing and hiding

`ShowDependencies` and `HideDependencies` take one `DependencySource` value, which can combine several sources with `|`, e.g. `[ShowDependencies(DependencySource.Parameter | DependencySource.ReturnType)]`. Without an argument they apply to all sources. They can be placed at four levels:

| Level | Placement | Scope |
|---|---|---|
| File | `[diagram: ShowDependencies(…)]` | All types in the file |
| Type | On a type | All references in the type and its nested types |
| Method | On a method, constructor or indexer | Its parameters, return type and constraints |
| Parameter | On a parameter | That parameter only. Sources are not allowed here (warning) |

This is a hierarchical setting (4.5). For each reference, the **nearest** attribute that covers its source decides: parameter, then method, then the type, then its containing types from the inside out, then the file, then the default (hidden). On one element, a later attribute overrides an earlier one for the sources they share.

```csharp
using Csd;

[diagram: ShowDependencies(DependencySource.ConstructorParameter | DependencySource.EventType)]

namespace Shop.Orders;

[ShowDependencies(DependencySource.Parameter)]
[From<Product>(Side.Bottom), Draw<Product>(60)]      // route of the Order → Product dependency
public class Order
{
    public Order(IClock clock);                      // shown: file level
    public void AddLine(Product product, int qty);   // shown: type level
    public Invoice CreateInvoice();                  // hidden: ReturnType is not enabled anywhere

    [HideDependencies]
    public void Merge(Cart cart, [ShowDependencies] Discount discount);
                                                     // Cart hidden (method), Discount shown (parameter)
}

// IClock, Product, Invoice, Cart and Discount are assumed to be declared in the same file.
// "Shown" means the reference is enabled; an edge is only drawn between declared types (5.1).
```

#### Edge rules

- At most one dependency edge per pair of types, however many references there are. It is shown if at least one of its references is shown.
- No dependency edge is drawn where another edge from `A` to `B` is drawn (association, aggregation, composition, generalization or realization), and none from a type to itself.
- As for all edges, both ends must be declared in the `.csd` and not hidden. References from hidden members or types (4.5) do not count.
- The route is set with the type-level `Draw<B>` (4.4, 4.7).

### 5.4 Nested types

A nested type is declared inside its containing type, exactly as in C#. It is drawn as a **separate box**, connected to the box of its containing type by a **nesting edge**: a solid line with a circled plus (⊕) at the containing type's end.

```csharp
[Position(40, 60)]
public class Order
{
    public OrderState State { get; }

    [Position(40, 300), From(Side.Bottom), Draw(40)]   // own box; route of the nesting edge
    public enum OrderState { Draft, Placed, Shipped }

    [Position(320, 300)]                               // own box, nesting edge routed automatically
    private class Snapshot { }
}
```

- **A type …** A nested type is a type in its own right: all type-level attributes (`Position`, `Size`, `Color`, `Draw<T>`, …) apply to it. Its position is absolute on the canvas, not relative to the containing type.
- **… and a member.** It is also a member of its containing type, so the member attributes `Draw(path)`, `From` and `To` apply to its nesting edge. The nesting edge cannot be hidden on its own: it is drawn whenever both boxes are (`NoEdge` on a nested type is ignored with warning CSD0105). The path starts at the containing type (4.7).
- The nested type is not listed as a member in the containing type's box.
- Each nested type gets one nesting edge, to its direct containing type. Deeper nesting forms a chain.
- The nesting edge does not replace other edges between the two types. For example, a property of the nested type in the containing type still creates an association. Only dependency edges are suppressed where the nesting edge is drawn (5.3).
- **Box header:** the simple name (`OrderState`) when the nesting edge is drawn, otherwise (container hidden) the qualified name (`Order.OrderState`), so the containment stays visible. With `[diagram: ShowTypeVisibility]`, the visibility symbol is put in front, as for all types (`+ OrderState`, `- Snapshot`).
- **Hiding:** `Hide` on a containing type also hides its nested types (4.5). To show a nested type without its container, mark the container `Hide` and the nested type `Show`. It is then drawn without a nesting edge and with its qualified name.
- **Matching and filtering** (6.1, 6.2) use the qualified name, e.g. `Shop.Orders.Order.OrderState`. A nested type is included together with its containing type unless it is excluded explicitly, e.g. `Exclude("Shop.Orders.Order.Snapshot")`.
- Skeleton generation (6.3) keeps nested types inside their containing type's file.

---

## 6. Conversion

### 6.1 C# → `.csd` (create)

1. Parse the source files with Roslyn and merge `partial` declarations.
2. Filter types using `Include` and `Exclude`.
3. Remove method, accessor and constructor bodies, field and property initializers (`const` values stay), static constructors, destructors and real attributes. XML doc comments are kept. A field declaring several variables is written as one declaration per variable, each with the doc comment (3.2). Interface members that are not public are left out (3.3).
4. Expand records and primary constructors (3.5).
5. Write the declarations with `using Csd;`, `[diagram: Version("…")]` and an `Include` for the namespaces found, but without layout attributes. Layout comes from auto-layout on first open.

### 6.2 C# → `.csd` (update)

Same as 6.1, but keeps the existing diagram attributes:

- Types are matched by **fully qualified name**; members by **name + parameter types**.
- Matched items keep their diagram attributes.
- New items get defaults and are placed by the editor.
- Removed items lose their attributes, and edges referring to them are dropped.
- Renames are treated as a delete followed by an add: the renamed item loses its diagram attributes and is placed again like a new item.

### 6.3 `.csd` → C# skeleton

1. Remove all diagram attributes, `[diagram: …]` and `using Csd;`.
2. Methods, constructors and operators without a body get the body `throw new NotImplementedException();`. Existing bodies (3.2), XML doc comments and delegates are written as they are.
3. Auto-properties stay as they are; properties with explicit accessors get throwing accessors.
4. Write one `.cs` file per top-level type, at `<output folder>/<Namespace path>/<TypeName>.cs`, e.g. `Shop/Orders/Order.cs` for `Shop.Orders.Order`. Generic types use the name without type parameters.

---

## 7. Complete example

```csharp
using Csd;
using System;
using System.Collections.Generic;

[diagram: Version("0.2"), Title("Orders"), Include("Shop.Orders.*")]

namespace Shop.Orders;

[Position(40, 60), Size(260, 180)]
[Note("Aggregate boundary", 500, 40)]
[From<IAggregateRoot>(Side.Bottom), Draw<IAggregateRoot>(20)]
public class Order : IAggregateRoot
{
    public Guid Id { get; }

    [Composition, From(Side.Right), Draw(40, -60, 30)]
    public IReadOnlyList<OrderLine> Lines { get; }

    [Hide]
    public Customer? Customer { get; set; }

    public void AddLine(Product product, int qty);
    private decimal CalculateTotal();
}

[Position(320, 60)]
public record OrderLine
{
    public Product Product { get; init; }
    public int Quantity { get; init; }

    public OrderLine(Product Product, int Quantity);
}

[Position(40, 260), Collapsed]
public interface IAggregateRoot { }
```

---

## 8. Open questions

None at the moment.

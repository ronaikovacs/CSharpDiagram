[← CSD wiki](../README.md)

# Attribute Cheat Sheet

All diagram attributes, on one page. They need `using Csd;` at the top of the file. Attributes without arguments are written without parentheses: `[Hide]`.

New to the format? Start with [CSD Files Explained](../csd-files/README.md).

## Whole diagram — `[diagram: …]`

| Attribute | Example | Does |
|---|---|---|
| `Version` | `Version("0.2")` | format version |
| `Title` | `Title("Orders")` | diagram title |
| `Include` | `Include("Shop.Orders.*")` | types brought in by *Update from Code* |
| `Exclude` | `Exclude("Shop.Orders.Internal.*")` | types left out of `Include` |
| `MemberStyle` | `MemberStyle(MemberStyleKind.CSharp)` | `Uml` (default) or `CSharp` member lines |
| `ShowTypeVisibility` | `ShowTypeVisibility` | shows `+` / `-` before type names |
| `Canvas` | `Canvas(2000, 1200)` | canvas size |
| `Note` | `Note("Draft", 600, 40)` | free note at (x, y) |
| `ShowDependencies` | `ShowDependencies(DependencySource.Parameter)` | show "uses" lines (see below) |

## Boxes — on a type

| Attribute | Example | Does |
|---|---|---|
| `Position` | `Position(40, 60)` | top-left corner |
| `Size` | `Size(300, 120)` | fixed size (default: fit content) |
| `Collapsed` | `Collapsed` | header only |
| `Color` | `Color("#ffe4b5")`, `Color("moccasin")` | fill colour |
| `Note` | `Note("Aggregate root", 0, -60)` | attached note, (x, y) from the box corner |
| `Hide` / `Show` | `Hide` | take off the picture / show again inside a hidden parent |

## Lines for members — on a field or property

| Attribute | Example | Does |
|---|---|---|
| `Association` | `Association` | plain line (the default) |
| `Aggregation` | `Aggregation` | hollow diamond |
| `Composition` | `Composition` | filled diamond |
| `NoEdge` | `NoEdge` | no line; list the member in the box |
| `Label` | `Label(10, -20)` | move the role name, relative to the line's middle |
| `From` | `From(Side.Right, 0.3)` | where the line leaves the box (side, 0–1 along it) |
| `To` | `To(Side.Left)` | where it meets the target box |
| `Draw` | `Draw(40, -60, 30)` | the route, as segment lengths (needs `From`) |
| `Hide` / `Show` | `Hide` | hide the member and its line |

A nested type takes `From`, `To` and `Draw` for its ⊕ nesting line.

## Lines to base types — on the deriving type

C# allows no attributes in a base list, so these go on the type and name the target:

| Attribute | Example | Does |
|---|---|---|
| `From<T>` | `From<Entity>(Side.Top)` | where the line to `T` leaves this box |
| `To<T>` | `To<Entity>(Side.Bottom, 0.25)` | where it meets `T` |
| `Draw<T>` | `Draw<Entity>(40, 120)` | its route (needs `From<T>`) |

For C# before 11, use the string form: `From(nameof(Entity), Side.Top)`. Setting: `csd.typeLevelEdgeForm`.

## Routes in one minute

`Draw(40, -60, 30)` with `From(Side.Right)`: **right 40, up 60, right 30**, then on to the target.

- The first number goes straight out of the `From` side (always positive).
- Each next number turns 90°: on a horizontal segment `+` is right and `−` is left; on a vertical one `+` is down and `−` is up.

## Dependencies — file, type, method or parameter

| Attribute | Example |
|---|---|
| `ShowDependencies` | `ShowDependencies(DependencySource.Parameter \| DependencySource.ReturnType)` |
| `HideDependencies` | `HideDependencies` (all sources) |

Sources: `Parameter`, `ReturnType`, `ConstructorParameter`, `GenericConstraint`, `BaseTypeArgument`, `EventType`, `All`. The nearest attribute wins: parameter → method → type → file.

## Enums used by attributes

| Enum | Values |
|---|---|
| `Side` | `Top`, `Bottom`, `Left`, `Right` |
| `MemberStyleKind` | `Uml`, `CSharp` |
| `DependencySource` | see above (combine with `\|`) |

Full rules and edge cases: [csd-syntax.md, section 4](../../docs/csd-syntax.md#4-diagram-attributes).

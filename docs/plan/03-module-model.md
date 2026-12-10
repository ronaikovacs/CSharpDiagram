# Phase 03 — Module: Model

> Code: `Csd.Core.Model` · Status: **done** · Signed off by the user on 2026-12-07. (contract detailed and all tasks done 2026-12-06, overnight run.)

## Goal

Read `.csd` text into a model of types, members and diagram attributes, with diagnostics, as specified in csd-syntax.md 2–4.

## Entry criteria

- Phase 01 signed off; dependencies done: Contracts.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** Roslyn parsing (`LanguageVersion.Latest`); collecting `[diagram: …]` lists wherever Roslyn attaches them; types (incl. partial merging, nested types, records expanded, delegates), members, modifiers, doc comments; recognizing diagram attributes (unqualified with `using Csd;`, qualified, aliases, optional `Attribute` suffix); argument parsing incl. generic and string type-level forms; the warnings and info messages of csd-syntax.md 2–4 that need only the parsed file (syntax, attribute placement and arguments) — those that need edges or visibility (e.g. route attributes on a member that creates no edge, unknown type-level targets, `Show` inside a hidden type) are reported by Diagram, and Service merges both into `RenderResult.diagnostics`; element ids (diagram-contract 3.2); source ranges.
- **Out:** edges, visibility resolution, geometry (Diagram); writing text (Editing).

**Depends on:** Contracts.

**Owned data:** `CsdModel` (immutable): types, members, attributes with their source spans, file settings, diagnostics. Also the catalogue of Csd attribute names, which Editing uses to recognise diagram attributes (spike T-0002).

**Key interfaces (names, detailed at phase start):** `CsdParser` (text → `CsdModel`), `CsdModel`, `TypeDecl`, `MemberDecl`, `DiagramAttribute`, `FileSettings`; Roslyn walkers in `Model.Internal` (Visitor, ADR 0009).

**Rough scope:** Large: the attribute catalogue (csd-syntax 4.2) and its rules. Golden tests per spec section.

**Acceptance criteria (high level)**

- `examples/AbstractFactory/AbstractFactory.csd` and every code example in csd-syntax.md parse into the expected model.
- Each warning/info rule of csd-syntax.md 2–4 owned by Model has a test.
- Semantic diagnostics (CS0501, CS8968, …) are never reported; syntax errors are.
- Element ids match diagram-contract 3.2.

## Contract

Written 2026-12-06 at the start of the phase (overnight run; decisions D-01..D-18 are listed at the end and in the night report). Namespace `Csd.Core.Model`; implementation in `Csd.Core.Model.Internal`. Model uses Contracts (`Range`, `Position`, `Diagnostic`, `DiagnosticSeverity`, `TypeKind`, `Side`) and Roslyn (`Microsoft.CodeAnalysis.CSharp`, already allowed for Model in architecture.md).

### Entry point

```csharp
public static class CsdParser
{
    // Parses with LanguageVersion.Latest. Never throws for bad input; problems become diagnostics.
    public static CsdModel Parse(string text, CancellationToken cancellationToken = default);
}
```

### Model (immutable records)

| Type | Holds |
|---|---|
| `CsdModel` | `Tree` (Roslyn `SyntaxTree`, D-01), `File` (`FileSettings`), `Usings`, `Types` (all types incl. nested, partial parts merged, in file order of their first part), `Diagnostics` (Model's own, see below). Helper `FindType(id)`. |
| `FileSettings` | Values from `[diagram: …]` lists (last wins): `Version` (raw text; readers treat an unsupported value as `FormatVersion.Current`, D-04), `Title`, `Include`, `Exclude`, `Canvas` (`CanvasSize?`), `MemberStyle`, `ShowTypeVisibility`; `Attributes` (all file-level attributes in order, notes and dependency settings included, for Diagram and Editing); `Lists` (the `[diagram: …]` `AttributeListSyntax` nodes). |
| `UsingDirective` | `Name` (as written, whitespace removed), `Alias?`, `IsStatic`, `IsGlobal`, `Namespace` (enclosing namespace, `""` at file level). Diagram resolves names with these (csd-syntax 4.4). |
| `TypeDecl` | `Id` (diagram-contract 3.2), `Name`, `Namespace`, `ContainingTypeId?`, `Kind` (`TypeKind`), `Visibility`, `IsAbstract`, `IsStatic`, `IsSealed`, `IsPartial`, `TypeParameters`, `Constraints`, `BaseTypes` (`TypeRef`s in base-list order, duplicates across parts removed), `Members`, `Attributes`, `Doc?`, `Source` (`Range` of the first part's declaration, attributes included, trivia excluded), `Parts` (the declaration syntax nodes). |
| `MemberDecl` | `Id`, `Name`, `Kind` (`MemberKind`), `Visibility`, `IsStatic`, `IsAbstract`, `Type?` (field/property/event/indexer type, method/operator return type; null for constructors and enum literals), `Parameters`, `Accessors` (`"get"`, `"set"`, `"init"`, `"add"`, `"remove"`), `TypeParameters`, `Constraints`, `Attributes`, `Doc?`, `Source`, `Syntax` (null when synthesized), `IsSynthesized` (record expansion, delegate `Invoke`). |
| `ParameterDecl` | `Name`, `Type`, `Modifier?` (`ref`, `out`, `in`, `params`, `this`), `HasDefault`, `Attributes`. |
| `TypeConstraint` | `TypeParameter`, `Types` (type constraints only; `class`, `struct`, `new()` are dropped). |
| `TypeRef` | `Name` (as written without type arguments, e.g. `List`, `Shop.Data.IRepository`, `int`), `Arguments`, `IsNullable`, `ArrayRank`, `Text` (as written, whitespace removed except one space between two words, e.g. `Dictionary<string,int>`). Arrays: `Name` `"[]"`, the element type as the single argument, `ArrayRank` set; tuples: `Name` `"(,)"` with the element types as `Arguments`; pointers: `Name` `"*"`. Diagram does unwrapping and resolution. |
| `Visibility` (enum) | `Public`, `Private`, `Protected`, `Internal`, `ProtectedInternal`, `PrivateProtected`; defaults applied (top-level types internal, nested types and class/struct members private, interface members and enum literals public). |
| `MemberKind` (enum) | `Field`, `Property`, `Method`, `Constructor`, `Event`, `Indexer`, `Operator`, `ConversionOperator`, `EnumLiteral`. |

Element ids follow diagram-contract 3.2. Not spelled out there and decided here (D-02, written into 3.2): constructors `T::Order(Guid)`, indexers `T::this[int]`, operators `T::operator+(Money,Money)`, conversions `T::implicit operator decimal(Money)`; parameter types as written with whitespace removed and without modifiers (`ref`, `params`, …); the delegate member is `T::Invoke(…)`. Fields and events with several declarators (`int a, b;`) give one member each.

Records (csd-syntax 3.5): a hand-written primary constructor is expanded — one synthesized constructor, plus for records one synthesized property per parameter (`get; init;`, or `get; set;` for a non-`readonly` `record struct`) unless a member of that name is declared. Delegates get one synthesized `Invoke` method (D-08). Interface members are not marked abstract unless written so; the model stays faithful to the text (D-09).

### Diagram attributes

`DiagramAttribute` is an abstract record with one nested sealed record per attribute of csd-syntax 4.2, each with typed arguments, the `Syntax` (`AttributeSyntax`) and its `Source` range (for Roslyn-free modules, D-24):

`Version(string)`, `Title(string)`, `Include(patterns)`, `Exclude(patterns)`, `Canvas(int, int)`, `MemberStyle(MemberStyleKind)`, `ShowTypeVisibility`, `Position(int, int)`, `Size(int, int)`, `Collapsed`, `Color(string)`, `Note(string, int, int)`, `Hide`, `Show`, `ShowDependencies(DependencySource, bool SourcesGiven)`, `HideDependencies(…)`, `EdgeKind(AssociationKind, string? Multiplicity, string? OwnerMultiplicity)` (for `Association`, `Aggregation`, `Composition`), `NoEdge`, `Label(string, int, int)`, `Draw(TypeRef? Target, path)`, `From(TypeRef? Target, Side, double At)`, `To(TypeRef? Target, Side, double At)`, and `Invalid(string Name, string Reason)` for a recognised diagram attribute whose arguments or placement are wrong, or with an invalid colour or path (CSD0007, CSD0009) (kept so Editing can find and replace it; Diagram ignores it).

- **Recognition** (csd-syntax 4.1): unqualified names count only with `using Csd;` (also `global using`, or in an enclosing namespace); `Csd.X` and aliases (`using D = Csd;`, `D.X`) always; the `Attribute` suffix is optional. Other attributes are ignored silently (3.4).
- **Targets:** generic form `Draw<T>` → `Target` from the type argument; string form → `Target` parsed from the string as a C# type, or from `nameof(X)`.
- **Enums in Model:** `DependencySource` (flags: `Parameter`, `ReturnType`, `ConstructorParameter`, `GenericConstraint`, `BaseTypeArgument`, `EventType`, `All`), `MemberStyleKind` (`Uml`, `CSharp`), `AssociationKind` (`Association`, `Aggregation`, `Composition`). `Side` is the Contracts enum.
- **`DiagramAttributeCatalog`** (public, static): one entry per attribute name with where it applies and whether it is repeatable. Editing uses it to recognise diagram attributes in text (spike T-0002).
- **Placement:** `[diagram: …]` lists attached to the first namespace or type declaration of the file are file-level; anywhere else they are ignored with a warning. Attributes on a type, member or parameter where 4.2 does not allow them become `Invalid` with a warning (D-05).

### Diagnostics owned by Model

Codes `CSD0001`–`CSD0099` belong to Model, `CSD0100`–`CSD0199` to Diagram (D-03). Roslyn syntax errors keep their own codes; semantic diagnostics are never computed.

| Code | Severity | Rule (csd-syntax) |
|---|---|---|
| `CS…` | error | Syntax errors from the parser (3.2) |
| CSD0001 | warning | `[diagram: …]` list not at file level; ignored (2) |
| CSD0002 | warning | Body, expression body or initializer; ignored by the diagram (3.2) |
| CSD0003 | warning | Single-valued attribute set twice on one element (also across partial parts); the last wins (3.1) |
| CSD0004 | warning | `Csd.X` that is not a diagram attribute (4.1) |
| CSD0005 | warning | Diagram attribute not allowed on this element; ignored (4.2, D-05) |
| CSD0006 | warning | Invalid arguments; ignored (4.2) |
| CSD0007 | warning | Invalid colour (4.2 `Color`) |
| CSD0008 | warning | Anchor position outside 0–1; clamped (4.6) |
| CSD0009 | warning | `Draw` without numbers or with a first number ≤ 0; ignored (4.7) |
| CSD0010 | warning | More than one of `Association`, `Aggregation`, `Composition`, `NoEdge` on a member; the last wins (4.3, D-07) |
| CSD0011 | warning | Sources on a parameter-level `ShowDependencies` / `HideDependencies`; the sources are ignored (5.3) |
| CSD0012 | info | Unqualified diagram attribute whose name is also a type declared in the file (4.1) |
| CSD0013 | warning | `Version` not supported by this build; read as the latest version (4.2, D-04) |
| CSD0014 | warning | In format 0.2: multiplicity arguments of an edge kind or the text of `Label`; ignored (4.3, D-108) |
| CSD0015 | error | A field or field-like event declaring more than one variable; each is still read (3.2, D-173) |
| CSD0016 | error | `private`, `protected` or `internal` on an interface member; read as written (3.3, D-174) |

Reported by Diagram instead (they need edges, matching or visibility): `Draw` without `From` (4.7), route attributes on a member that creates no edge (4.3), unknown type-level targets and per-target duplicates (4.4), `Show` on a member of a hidden type (4.5) (D-06).

### Patterns

Visitor (ADR 0009): `CSharpSyntaxWalker` subclasses in `Model.Internal` collect types, members and attribute lists.

### Decisions taken at phase start (overnight run, all reversible)

| Id | Decision | Affects |
|---|---|---|
| D-01 | Model's public types carry Roslyn syntax (`SyntaxTree`, nodes) so Editing can compute spans without re-parsing. | Model, Editing |
| D-02 | Member id formats for constructors, indexers, operators, conversions and delegates; parameter modifiers dropped. Written into diagram-contract 3.2. | Model, fixtures |
| D-03 | Diagnostic code ranges: Model CSD0001–0099, Diagram CSD0100–0199. | Model, Diagram |
| D-04 | An unsupported `Version` gives a warning and is read as the latest version (the spec only covers a missing `Version`). | Model |
| D-05 | A diagram attribute in a place 4.2 does not allow gives a warning and is ignored. | Model |
| D-06 | The rules that need edges, target matching or visibility are Diagram's (list above). | Model, Diagram |
| D-07 | Several edge-kind attributes on one member: warning, the last wins. | Model |
| D-08 | A delegate is a type with one synthesized `Invoke` member. | Model, Diagram |
| D-09 | Interface members are not implicitly abstract in the model. | Model, Diagram |
| D-10 | `const` fields are static (underlined in UML). | Model, Diagram |
| D-11 | A constructor initializer (`: base(x)`) is implementation → CSD0002. | Model |
| D-12 | Synthesized members (record properties, then the constructor) come before declared members. | Model, Diagram |
| D-13 | Field-like events have no accessors; destructors and incomplete members are not in the model. | Model |
| D-14 | Explicit interface implementations are named `IFoo.Bar` in ids, shown as `Bar` in boxes; generic method ids carry their arity (`` Get`1(int) ``). Changed 2026-12-07 after review (T-0038). | Model, Diagram, Editing |
| D-15 | The anchor position of `From` / `To` is the record property `At` (C# forbids a member named like the sibling record `Position`). Each attribute is a nested record of `DiagramAttribute` (`DiagramAttribute.Position`, …). | Model, Diagram, Editing |
| D-16 | On a record's primary-constructor parameter, `[property: X]` goes to the synthesized property and `[X]` to the constructor parameter. | Model |
| D-17 | `Canvas` and `Size` need positive numbers; `Include` / `Exclude` need at least one pattern; otherwise CSD0006. | Model |
| D-18 | Attributes on accessors, type parameters and lists with other targets (`return:`, `field:`, …) are ignored silently. A `[diagram: …]` list is file-level when it is attached to the file's first namespace or type. | Model |

## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0015](../tasks/T-0015-parser-and-types.md) | Parser, syntax diagnostics, types, usings and ids | — |
| [T-0016](../tasks/T-0016-members.md) | Members, type references, records and delegates | T-0015 |
| [T-0017](../tasks/T-0017-diagram-attributes.md) | Diagram attributes: recognition, arguments, placement, file settings | T-0016 |
| [T-0018](../tasks/T-0018-model-diagnostics-and-golden-tests.md) | Remaining Model diagnostics and golden tests on the spec examples | T-0017 |

## Agents and handoffs

| Step | Role | Input | Output (handoff artifact) |
|---|---|---|---|
| 1 | Architect / designer | This outline, specs, ADRs | *Contract* section added to this doc: public types and their responsibilities; tasks `T-NNNN` created in `docs/tasks/` |
| 2 | Implementer | One task file | Code + unit tests on a short-lived branch; task status `review` |
| 3 | Tester | Task acceptance criteria | Additional tests (golden tests on fixtures where relevant); test notes in the task file |
| 4 | Reviewer | Diff, task, architecture rules | Review notes; task `done` or back to step 2 |

Parallelism only for tasks that touch separate files. **Final say:** the user. Stop and ask when the spec is ambiguous, when a change needs a new module dependency (ADR), or when the contract (diagram-contract.md) has to change.

## Exit criteria

- All tasks of this phase `done`; acceptance criteria above met.
- `dotnet build`, `dotnet test` pass; architecture tests pass.
- Specs updated where the implementation clarified them.
- User sign-off.

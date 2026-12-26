# CSD tool — Component contract

> **Protocol version 0.1** · Status: draft.
> Defines how the parts of the CSD editor talk to each other, so they can be built in parallel.
> The file format is specified in [csd-syntax.md](csd-syntax.md); app decisions are in [app-decisions.md](app-decisions.md).

## Contents

1. [Components](#1-components)
2. [Flows](#2-flows)
3. [Common types](#3-common-types)
4. [Diagram model](#4-diagram-model)
5. [Canvas edits](#5-canvas-edits)
6. [Host ↔ Engine (JSON-RPC)](#6-host--engine-json-rpc)
7. [Host ↔ Canvas (messages)](#7-host--canvas-messages)
8. [Text measurement](#8-text-measurement)
9. [Versioning and errors](#9-versioning-and-errors)
10. [Fixtures and parallel work](#10-fixtures-and-parallel-work)

---

## 1. Components

| Component | Technology | Responsibility |
|---|---|---|
| **Engine** (`Csd.Core` + `Csd.Engine`) | .NET 10 console process; `Csd.Core` is a `net10.0` library | Parses `.csd` text with Roslyn, derives edges, does auto-layout and routing, computes all geometry, turns canvas edits into text edits, exports SVG. Holds **no document state**. |
| **Canvas** | TypeScript, runs in a webview | Draws the diagram model and handles interaction (select, drag, reroute, context menus). Does **no** parsing, layout or routing of its own, except for provisional feedback while dragging (5.3). |
| **Host** | VS Code extension (TypeScript); later a Visual Studio extension (C#, WebView2) | Owns the document. Registers the diagram as the default editor for `*.csd`, starts the engine, passes messages between canvas and engine, applies text edits to the document. |

Principles:

- **The text is the only source of truth.** The canvas never changes the diagram directly. It sends an edit, the engine turns it into a text edit, the host applies it, and the changed text produces a new model.
- **The engine computes all geometry.** Box sizes, anchors, routes and label positions come from one implementation, which SVG export and the Visual Studio host reuse.
- **One editor at a time.** A `.csd` opens as a diagram by default. The code view is the editor's normal text editor, opened with "Open With… / Reopen Editor With…" or the canvas command *Open as Code* (7.2). Both work on the same document, so undo, save and dirty state are the editor's own.

```
 ┌────────────┐  postMessage (7)  ┌───────────────────┐  JSON-RPC over stdio (6)  ┌──────────┐
 │   Canvas   │ ◄───────────────► │       Host        │ ◄───────────────────────► │  Engine  │
 │ (webview)  │                   │ (owns the doc)    │                           │ (.NET)   │
 └────────────┘                   └───────────────────┘                           └──────────┘
```

---

## 2. Flows

### 2.1 Open and render

1. The user opens `Shop.csd`. The host creates the diagram editor and the canvas webview.
2. The canvas sends `ready` with its measured text metrics (8).
3. The host calls `diagram/render` with the document text and version.
4. The engine returns a `RenderResult` (6.2). The host forwards it to the canvas as `model`.

### 2.2 Text changed

Any change to the document (typing in the code view, undo, redo, a git checkout, an applied canvas edit) makes the host call `diagram/render` again, debounced by about 150 ms, and send the new `model`. The canvas keeps the selection and viewport when element ids (3.2) are unchanged.

### 2.3 Canvas edit

1. The user drops a dragged box. The canvas sends `edit` with a `CanvasEdit` (5) and the `documentVersion` of the model it was looking at.
2. If the document version has changed since, the host drops the edit, sends `editRejected` with reason `stale` (7.1) and then the current model (the canvas redraws from it).
3. Otherwise the host calls `diagram/edit` with the text, version and edit.
4. The engine returns `TextEdit[]` against that text (minimal edits, see app-decisions).
5. The host applies all text edits as **one** document change, so one undo step undoes the whole canvas action.
6. The change triggers flow 2.2, which delivers the new model.
7. If the engine returns no text edits (the edit changes nothing, e.g. a route nudged by less than the jog threshold), there is no document change. The host then sends the current model again at once, so the canvas drops its provisional state (5.3).

---

## 3. Common types

JSON uses camelCase property names. Enumerations are camelCase strings. Optional properties are omitted when absent (never `null`, unless stated). The TypeScript definitions below are normative; the C# side mirrors them as records (`Csd.Core.Contracts`), and `@csd/contract` is generated from those records (ADR 0007).

- **Numbers:** text positions (`line`, `character`), `documentVersion`, `routed` and the `route` lengths are integers; all other numbers (geometry, metrics, settings) may have fractions.
- **Unions** (`CanvasEdit`, the messages of 7) carry their discriminator `kind` / `type`; it may appear anywhere in the object.

### 3.1 Geometry and text positions

```ts
interface Point { x: number; y: number }                     // diagram units, origin top-left (csd-syntax 4.1)
interface Rect  { x: number; y: number; width: number; height: number }

type Side = "top" | "right" | "bottom" | "left";             // anchors (csd-syntax 4.6)

// Text positions as in LSP: 0-based line, 0-based UTF-16 column.
interface Position { line: number; character: number }
interface Range    { start: Position; end: Position }
interface TextEdit { range: Range; newText: string }
```

### 3.2 Element ids

Ids are stable strings built from the model, so they survive re-rendering and are the same in the engine, the canvas and fixtures.

| Element | Id format | Example |
|---|---|---|
| Type | Fully qualified name; generic arity as `` `n `` ; nested types joined with `.` | `Shop.Orders.Order`, `Shop.Data.Repository`1`, `Shop.Orders.Order.OrderState` |
| Member | `<typeId>::<name>`, methods, constructors, indexers and operators with parameter types; generic methods with their arity as `` `n `` | `Shop.Orders.Order::Lines`, `Shop.Orders.Order::AddLine(Product,int)`, `` Shop.Data.Repo::Get`1(int) `` |
| Member edge | `<kind>:<memberId>` | `composition:Shop.Orders.Order::Lines` |
| Nesting edge | `nesting:<nestedTypeId>` | `nesting:Shop.Orders.Order.OrderState` |
| Type-level edge | `<kind>:<sourceTypeId>-><target as written, normalized>` | `realization:Shop.Orders.Order->IAggregateRoot` |
| Note | `note:<ownerId>#<index>`, `file` for file-level notes, index in file order | `note:file#0`, `note:Shop.Orders.Order#0` |

Parameter types in member ids are written as in the declaration with whitespace removed, without parameter modifiers (`ref`, `out`, `in`, `params`, `this`). Names of the other member kinds: constructors use the type name (`Shop.Orders.Order::Order(Guid)`), indexers `this` (`…::this[int]`), operators `operator` plus the symbol (`…::operator+(Money,Money)`), conversion operators `implicit operator T` / `explicit operator T` (`…::implicit operator decimal(Money)`), a delegate's signature `Invoke` (`Shop.OrderHandler::Invoke(Order)`), and explicit interface implementations the interface plus the name (`…::ILogger.Log(string)`). Fields and events with several declarators give one member each. Ids are opaque to the canvas: it compares them but never parses them. One exception: a box's context menu lists the hidden elements whose id starts with the box id plus `::` (its hidden members, D-89).

---

## 4. Diagram model

```ts
interface DiagramModel {
  title?: string;
  canvas?: { width: number; height: number };   // from Canvas(…); otherwise the canvas grows to fit
  bounds: Rect;                                 // extent of everything drawn
  boxes: Box[];
  edges: Edge[];
  notes: Note[];
  hidden: HiddenElement[];                      // for a "show hidden elements" menu
  settings: DiagramSettings;                    // file settings, for the Diagram Settings popup
  typeNames?: string[];                         // type names declared or used in the file, sorted, for the member form's type picker (D-147)
}

type MemberStyle = "uml" | "cSharp";
type DependencySourceKind = "parameter" | "returnType" | "constructorParameter" | "genericConstraint"
                      | "baseTypeArgument" | "eventType";

interface DiagramSettings {
  memberStyle: MemberStyle;                     // from MemberStyle(…); "uml" when absent
  dependencies: DependencySourceKind[];           // sources shown at file level (ShowDependencies / HideDependencies in [diagram: …])
  templateBoxes: boolean;                       // true with ShowTemplateBoxes
  scopedDependencies: boolean;                  // true if a type, method or parameter has its own dependency attribute
  include: string[];                            // Include(…) patterns in file order
  exclude: string[];                            // Exclude(…) patterns in file order
}
```

### 4.1 Boxes

```ts
type TypeKind = "class" | "interface" | "struct" | "record" | "recordStruct" | "enum" | "delegate";
type TypeShape = "class" | "abstractClass" | "staticClass" | "interface" | "struct" | "record" | "recordStruct";
type NewTypeShape = TypeShape | "enum";   // the palette's kinds (addType, D-181)
type Access = "public" | "private" | "protected" | "internal" | "protectedInternal" | "privateProtected";

interface Box {
  id: string;
  kind: TypeKind;
  shape?: TypeShape;            // the kind as offered by the Kind menu; absent for enums and delegates
  access: Access;               // as written, or the C# default when no modifier is written
  header: {
    stereotype?: string;        // "interface", "record", … without « » (csd-syntax 3.7)
    name: string;               // as displayed: "Repository<T>" ("Repository" with a template box), "Order.OrderState", "+ Order"
    italic: boolean;            // abstract
    underline: boolean;         // static
  };
  bounds: Rect;                 // always set, also for auto-placed boxes; without the template box
  typeParameters?: TypeParameter[];  // in order; absent for a type that is not generic
  template?: TemplateBox;       // with ShowTemplateBoxes: the dashed box of a generic type (csd-syntax 3.7)
  positioned: boolean;          // true if the file has Position(…) for this type
  sized: boolean;               // true if the file has Size(…)
  collapsed: boolean;
  fill?: string;                // normalized CSS color from Color(…)
  compartments: Compartment[];  // in drawing order; empty compartments are omitted (csd-syntax 3.6)
  doc?: string;                 // doc comment summary as plain text, for tooltips
  source: Range;                // the declaration, for "Go to Code"
  memberKinds?: MemberSpecKind[];  // the kinds addMember accepts for this type; absent: none (e.g. delegates)
  references?: string[];        // T-0112: simple names of the types it names (base list, member, parameter and type-argument types) that the file declares nowhere, C# keyword types left out; absent: none
}

interface TypeParameter {
  name: string;                 // "T"
  constraints?: string;         // as written: "class, IEntity, new()"; absent when it has none
}

interface TemplateBox {
  lines: string[];              // one per type parameter: "T : IEntity"
  bounds: Rect;                 // absolute; over the top right corner of the box, moves with it
}

interface Compartment {
  kind: "attributes" | "operations" | "literals";
  top: number;                  // y offset of the separator line, relative to bounds.y
  lines: MemberLine[];
}

interface MemberLine {
  id: string;                   // member id (3.2)
  text: string;                 // fully formatted, e.g. "+ AddLine(product : Product, qty : int)"
  italic: boolean;
  underline: boolean;
  baseline: number;             // y offset of the text baseline, relative to bounds.y
  doc?: string;
  source: Range;
  noEdge?: boolean;             // true when listed only because of NoEdge: without it the member would be drawn as an edge (D-90)
  access: Access;               // as written, or the C# default (e.g. public in an interface)
  spec?: MemberSpec;            // the member as the member form shows it; absent when editMember / deleteMember do not apply
}

type MemberSpecKind = "field" | "property" | "method" | "constructor" | "event" | "literal";
type MemberModifier = "none" | "abstract" | "virtual" | "override";
type PropertyAccessors = "get" | "getSet" | "getInit";

interface ParameterSpec {
  name: string;
  type: string;                 // C# type as written, without ref/out/in/params
}

interface MemberSpec {
  kind: MemberSpecKind;
  name: string;                 // constructors: the type's name (without type parameters)
  access: Access;               // interface members and enum literals: the C# default; never written for them
  type?: string;                // the full C# type as written (e.g. "List<Line>", not the element type); a method's return type ("void" when absent); an event's delegate type; absent for literals and constructors
  multiplicity?: Multiplicity;  // fields and properties: applied to `type` as setMultiplicity does (5.2); in the model, the current one if it is 1, 0..1 or * (absent for dictionaries)
  isStatic?: boolean;           // also true for const fields; editMember keeps `const` while it stays true
  modifier?: MemberModifier;
  isReadonly?: boolean;         // fields only
  accessors?: PropertyAccessors;  // properties only
  parameters?: ParameterSpec[]; // methods and constructors, in order
}
```

The engine formats all text (member style, visibility symbols, `{readOnly}`, …). The canvas draws it as given, left-aligned at `bounds.x + padding` (8).

### 4.2 Edges

```ts
type EdgeKind = "generalization" | "realization" | "association" | "aggregation"
              | "composition" | "dependency" | "nesting";

interface Edge {
  id: string;
  kind: EdgeKind;
  source: string;               // box id; the From end (csd-syntax 4.6)
  target: string;               // box id; the To end
  member?: string;              // member id, for member edges
  points: Point[];              // absolute polyline, first point on the source box, last on the target box
  routed: number;               // how many leading points come from From + Draw(…): the anchor plus one per Draw number; 0 = fully automatic
  route?: number[];             // the Draw(…) path as written, if present; it starts at `from`
  from: Anchor;
  to: Anchor;
  labels: EdgeLabel[];
  qualifier?: Qualifier;        // qualified associations (csd-syntax 5.1): one line per qualifier, "name : type";
                                // the lines share the height of the box evenly and are centred;
                                // on a short edge the labels at the target end stand beside the box
  access?: Access;              // member edges: the member's access
  canSetMultiplicity?: boolean; // member edges: true if setMultiplicity applies; with a qualifier only to `0..1` and `*`
                                // the current multiplicity is spec.multiplicity, not a label: a derived `1` has no label (D-186);
                                // with a qualifier spec.multiplicity is absent and the label has it
  spec?: MemberSpec;            // member edges: as MemberLine.spec
}

interface Qualifier {
  lines: string[];
  bounds: Rect;
  parts: QualifierPart[];       // what the lines come from, for setQualifier: one per line
}

interface QualifierPart {
  type: string;                 // the C# type as written
  name?: string;                // absent when the line shows a default name (`key`, `Item1`)
}

interface Anchor {
  side: Side;
  position: number;             // 0..1 along the side
  fixed: boolean;               // true if set with From/To
}

interface EdgeLabel {
  role: "roleName" | "multiplicity" | "ownerMultiplicity" | "binding";  // binding: generalization and realization (csd-syntax 5.1); several bindings are one label per line, from top to bottom; placed by the engine, not movable
  text: string;
  position: Point;              // absolute, text baseline start
  anchor: "start" | "middle" | "end";
  underline: boolean;           // static member
  moved: boolean;               // roleName only: true if Label(…) sets its position
}
```

`points` keeps the end of a `Draw` path as a point even when the automatic part continues in the same direction, so `points[routed - 1]` is always where the written path ends (the canvas uses it for route editing). All other points are corners.

Markers follow from `kind`: hollow triangle at the target (generalization, realization), open arrow at the target (association, D-185, with the target's role name and multiplicity labels placed clear of it; dependency), hollow or filled diamond at the source (aggregation, composition; beyond the qualifier box, if there is one), ⊕ at the source (nesting). Realization and dependency lines are dashed, all others solid. The canvas draws markers and line styles; `points` end exactly on the box border.

### 4.3 Notes and hidden elements

```ts
interface Note {
  id: string;
  text: string;                 // may contain "\n"
  bounds: Rect;                 // absolute
  owner: "file" | string;       // "file", a box id or a member id
  connector?: Point[];          // dashed line from the owner (first point) to the note (last point); absent for file notes
}

interface HiddenElement {
  id: string;                   // type or member id
  name: string;                 // display name, e.g. "Order.Snapshot"
}
```

---

## 5. Canvas edits

A `CanvasEdit` describes **what the user did** in diagram terms. The engine decides which attributes to write.

### 5.1 Edit kinds

```ts
type CanvasEdit =
  | { kind: "moveBox";       box: string; x: number; y: number }                 // → Position
  | { kind: "resizeBox";     box: string; width: number; height: number }        // → Size
  | { kind: "resetSize";     box: string }                                       // removes Size
  | { kind: "setCollapsed";  box: string; collapsed: boolean }                   // adds/removes Collapsed
  | { kind: "setColor";      box: string; color?: string }                       // → Color; absent removes it
  | { kind: "rerouteEdge";   edge: string; points: Point[] }                     // → Draw, From, To
  | { kind: "resetRoute";    edge: string }                                      // removes Draw
  | { kind: "setAnchor";     edge: string; end: "from" | "to"; side: Side; position: number }  // → From / To
  | { kind: "resetAnchor";   edge: string; end: "from" | "to" }                  // removes From / To
  | { kind: "moveLabel";     edge: string; x: number; y: number }                // → Label (role name)
  | { kind: "setEdgeKind";   edge: string; edgeKind: "association" | "aggregation" | "composition" | "none" }
  | { kind: "addNote";       owner: "file" | string; text: string; x: number; y: number }
  | { kind: "moveNote";      note: string; x: number; y: number }
  | { kind: "setNoteText";   note: string; text: string }
  | { kind: "deleteNote";    note: string }
  | { kind: "hide";          element: string }                                   // → Hide
  | { kind: "show";          element: string }                                   // removes Hide, or adds Show
  | { kind: "setTitle";      title?: string }                                    // → Title; absent or empty removes it
  | { kind: "setTemplateBoxes"; shown: boolean }                                // → ShowTemplateBoxes; false removes it
  | { kind: "setMemberStyle"; style: MemberStyle }                               // → MemberStyle; "uml" removes it
  | { kind: "setDependencies"; sources: DependencySourceKind[] }                   // → file-level ShowDependencies
  | { kind: "setScope";      include: string[]; exclude: string[] }              // → Include / Exclude
  | { kind: "renameMember";  member: string; name: string }                      // the member's identifier
  | { kind: "setMultiplicity"; member: string; multiplicity: Multiplicity }      // the member's C# type
  | { kind: "setQualifier"; member: string; qualifiers: QualifierPart[] }     // the key type of the member's dictionary; empty removes it
  | { kind: "setAccess";     element: string; access: Access }                   // C# access modifiers of a type or member
  | { kind: "setTypeKind";   box: string; shape: TypeShape }                     // the type's keyword and modifiers
  | { kind: "addMember";     box: string; member: MemberSpec; edgeKind?: "association" | "aggregation" | "composition" }  // a new declaration
  | { kind: "editMember";    member: string; spec: MemberSpec }                  // rewrites the declaration
  | { kind: "deleteMember";  member: string }                                    // removes the declaration
  | { kind: "addBaseType";   box: string; base: string }                         // adds a type (box id) to the base list
  | { kind: "removeBaseType"; edge: string }                                    // removes a generalization / realization from the base list
  | { kind: "addType";       shape: NewTypeShape; name: string; x: number; y: number }  // a new empty type with Position
  | { kind: "deleteType";    box: string }                                       // removes the type
  | { kind: "renameType";    box: string; name: string }                         // renames the type and every reference to it in the file
  | { kind: "setTypeParameters"; box: string; parameters: TypeParameterChange[] }  // all type parameters afterwards; references follow
  | { kind: "arrange";       boxes?: string[] }                                  // lays out the boxes (all when absent) in layers
  | { kind: "batch";         edits: CanvasEdit[] };                              // one undo step

interface TypeParameterChange {
  name: string;                 // new or unchanged
  from?: string;                // the current name of an existing type parameter; absent: a new one
  constraints?: string;         // all its constraints: "class, IEntity, new()"; absent or empty: none; the current name of a renamed type parameter stands for it
}
```

All coordinates in edits are **absolute**. The engine converts them to what the format stores:

| Edit | Conversion |
|---|---|
| `moveNote`, `addNote` on a type or member | Relative to the owning type's box (csd-syntax 4.1) |
| `moveLabel` | Relative to the edge's midpoint |
| `setAnchor` | Writes `From` / `To` with the side and position. When `From` moves to **another side**, the edge's `Draw` is removed as well: its path was drawn for the old side and would be read from the new one (csd-syntax 4.7), so the route becomes automatic from the new anchor (D-85). On the same side, `Draw` is kept. |
| `rerouteEdge` | `points` is the user's orthogonal polyline from the source anchor to the target anchor, as last drawn on the canvas. The engine converts it to `From` plus `Draw(path…)` and writes it in canonical form (csd-syntax 4.7: jogs and zero segments removed, minimum stub, tail left automatic, `Draw` removed if fully automatic). `From` is always written with a `Draw`; `To` only if the end point is not where the router would put it. Type-level edges use the generic or string form according to the app setting (6.2). A polyline that runs back through its source box starts where it last leaves that box, and one that enters its target box before its end ends where it first enters it (passing within one unit of a border does not count); `From` and `To` follow from these points (D-92). The canvas never builds the path itself. |

Coordinates are rounded to whole units. The engine may snap them to a grid if the host asks for it (6.2).

### 5.2 Rules

- An edit that names an unknown id, or one that does not apply (e.g. `moveLabel` on a generalization), returns an `invalidEdit` error (9.2) and no text edits.
- An edit on a member of a field declaring several variables (an error, csd-syntax 3.2), on that member's edge or on a note it owns, first splits the declaration into one declaration per variable, each with a copy of the attributes (the doc comment stays on the first; a comment next to a variable goes to the end of its declaration); the edit then applies to the member's own declaration (D-173). Other such fields are left as they are.
- `setEdgeKind` with `"association"` removes `Aggregation` / `Composition`; it does not add `Association`, except that in a format 0.1 file a kind attribute with multiplicity arguments becomes `Association(…)` with the same arguments (0.2 has no such arguments). `"none"` replaces the kind attribute with `NoEdge`. `edge` may also be the id of a member line with `noEdge` (D-90): `"association"` removes `NoEdge`, `"aggregation"` / `"composition"` replace it with that attribute, `"none"` changes nothing.
- `hide` on a member edge's member hides the member, and with it the edge.
- `setTitle`, `setMemberStyle`, `setTemplateBoxes`, `setDependencies` and `setScope` change the first `[diagram: …]` list (one is added after the `using` directives when there is none) and remove the same attribute from the other file-level lists. `setDependencies` writes one `ShowDependencies(DependencySource.A | DependencySource.B …)` (`ShowDependencies` alone for all six sources) and removes file-level `HideDependencies`; an empty list removes both. Dependency attributes on types, methods and parameters are not touched (D-104). `setScope` writes one `Include(…)` and one `Exclude(…)` with the patterns in order; an empty list removes the attribute. `Include` / `Exclude` only steer *Update from Code* (csd-syntax 6.1).
- `renameMember` applies to fields, properties and events (also those drawn as edges); other members and record primary-constructor parameters return `invalidEdit`, as do a name that is not a C# identifier or one already used by another member or nested type of the type. A `Label` text is rewritten to the new name (format 0.1; dropped in 0.2, D-108). The result's `renamed` lists the ids that change (6.2).
- `setMultiplicity` (`type Multiplicity = "one" | "zeroOrOne" | "many"`) rewrites the member's type: `one` → the element type without `?`, `zeroOrOne` → the element type with `?`, `many` → the existing array or collection type, otherwise `List<T>` (the `?` is dropped). An existing collection becomes its element type for `one` / `zeroOrOne`. The owner multiplicity goes with them (no type can express it; 0.2 drops it). Multiplicity arguments of `Association` / `Aggregation` / `Composition` are removed (an `Association` with no other purpose is removed). For a qualified association (csd-syntax 5.1) only the value type of the dictionary changes: `many` → the existing array or collection, otherwise `List<V>`; `zeroOrOne` → the innermost element type `V`, without `?`. `ILookup<K, V>` is always `*`: `zeroOrOne` makes it `Dictionary<K, V>`. The kind of dictionary, its `?` and the key stay. `one` returns `invalidEdit`, because a key may have no value, as does `zeroOrOne` when the values are dictionaries themselves (D-108).
- `setQualifier` sets the qualifiers of a member's association (csd-syntax 5.1), in order. On a dictionary or `ILookup` only the key type changes: one qualifier writes its type, several write a tuple with their names, `(string idA, int idB)`. Any other field or property type becomes `Dictionary<K, T>`, with `T` the innermost element type (`Product`, `Product?`, `Product[]`, `List<Product>` and `HashSet<Product>` all give `Product`), so its multiplicity is then `0..1`. An empty list turns a dictionary back: into its value type when that is an array, a collection or a dictionary, otherwise into `List<V>`; so does an `ILookup<K, V>`. A `?` on a dictionary or collection is kept. The name of a single qualifier is written as `Qualifier`; otherwise the attribute is removed. Multiplicity arguments of the kind attribute are removed as by `setMultiplicity`; everything else on the member is kept. `invalidEdit`: a qualifier without a type, a type that does not parse, a tuple as the only qualifier, a name that is not an identifier, is used twice, or is not allowed in a C# tuple (`Item3` as the first name, `ToString`).
- `setAccess` accepts `public`, `private`, `protected` and `internal`; it replaces the access modifiers of the type or member on every partial part and keeps all other modifiers in their place; with none written, it is added before the other modifiers. `protectedInternal` / `privateProtected`, explicit interface implementations, interface members, enum literals, operators, static constructors, `override` and `partial` members, and access C# does not allow there (`private` on an abstract or virtual member, a property not wider than an accessor's own access, (`private` / `protected` on a top-level type, `protected` in a struct) return `invalidEdit`.
- `setTypeKind` changes the keyword (`class`, `interface`, `struct`, `record`, `record struct`) and the `abstract` / `static` modifiers of every part of the type; members, base list, attributes and comments are kept. Modifiers the new kind does not allow go (`sealed`, `readonly`, `ref`); `partial` stays right before the keyword. Members keep their access: leaving an interface writes `public` on members without an access modifier. Interface members are public (csd-syntax 3.3), so a type with a member that is not public (written or implied, or a property or indexer with a `private` / `protected` / `internal` accessor; explicit interface implementations, static constructors and nested types aside) cannot become an interface: `invalidEdit` names the member (D-174). The current kind is no change. Rules only the C# compiler checks (instance members in a static class, fields in an interface) are not checked, as in csd-syntax 3.2. Enums and delegates return `invalidEdit`, as do an interface or static class from a type with a primary constructor and an interface from a type without a body (D-103).
- `addMember` writes a declaration from the spec (D-145–D-148). The member goes after the last member of the same kind (fields, properties, events, methods; enum literals at the end), otherwise at the end of the body; for a partial type, into the first part. It is written in C# (`public string Name { get; set; }`, `public void Submit(Order order);` without a body, as csd-syntax 3.2 allows), with `multiplicity` applied to `type`. With `edgeKind` aggregation or composition, the kind attribute is written too (association needs none). Interface members get no access modifier and no `abstract` / `virtual` (implicit); `static` is written as given. Members of a static class are always `static`; an enum accepts only `literal` (name only). A `constructor` (D-184) is written as `access Name(…);` (the access from the spec, the type's name, no body as csd-syntax 3.2 allows), after the last constructor, otherwise before the first method, otherwise at the end of the body; `memberKinds` offers it for classes (not static), structs and records. For a constructor, `name` must be the type's name (without type parameters), `type`, `multiplicity`, `isStatic`, `modifier`, `isReadonly` and `accessors` must be absent, and the name checks below are replaced by one: another constructor of the type (a record's or class's primary constructor included) with the same parameter types is a clash. `invalidEdit`: a kind not in the box's `memberKinds`; `edgeKind` `none`, or `edgeKind` on a method, event or literal; for the other kinds, a name that is not a C# identifier, equals the type's name, or clashes with a member, nested type or type parameter of the type (methods and constructors may overload: a clash is the same name with the same parameter types); a `type` or parameter type that does not parse as a C# type; `abstract` outside an abstract class or interface. The result's `added` lists the new member's id and, if it is drawn as an edge, the edge's id (6.2).
- `editMember` rewrites the member's declaration from the spec: kind, access, modifiers, name, type, accessors, parameters. Everything the spec does not describe is kept (D-161): attributes (diagram attributes included), the doc comment and the position in the type; other modifiers (`sealed`, `new`, `required`, `async`, `extern`, `volatile`, `unsafe`); `const` while `isStatic` stays true; the accessor list as written (accessor access, bodies) while `accessors` is unchanged; a body, expression body or initializer while the kind stays the same; a method's type parameters and constraints; and a parameter's `ref` / `out` / `in` / `params` and default value while a parameter of the same name remains. The same checks as `addMember` apply (the member's own name does not clash). A change of kind, name or parameter types changes the member's id; the result's `renamed` lists the changed ids that exist before and after (a member that starts or stops being an edge has no edge id on one side). Members whose `spec` is absent in the model return `invalidEdit`: synthesized members, record primary-constructor parameters, explicit interface implementations, partial members, static constructors, operators, indexers (D-159). Instance constructors have a spec (D-184): `editMember` rewrites their access and parameters and keeps the body and a `: base(…)` / `: this(…)` initializer; the kind cannot change to or from `constructor`.
- `deleteMember` removes the declaration with its attributes and doc comment. The same members as for `editMember` return `invalidEdit`.
- `addBaseType` adds the type `base` (a box id) to the base list of `box`, written as the type's name relative to `box`'s namespace (with its type parameters, as the header shows them). A class base is written first and only on a class or record without one; an interface on any class, struct, record or interface. `invalidEdit`: the type itself, a type already in the list, a base that would make a cycle, enums, delegates and static classes as either end, a struct as the base, and a class base on a struct or interface or on a type that already has one (D-152). A first base not declared in the file counts as a class unless its name looks like an interface's (`I` and a capital letter, D-166). When the short name would mean another type from `box`, the name is written in full with `global::`. Rules only the compiler checks are not checked, as in csd-syntax 3.2: a sealed base, a record deriving from a class, type arguments the derived type does not declare.
- `removeBaseType` removes the base-list entry that `edge` (a generalization or realization edge id) is drawn for, on every partial part that lists it, with its base-constructor arguments (`B(…)`). A list left empty loses its `:`; constraints stay. Type-level `From` / `To` / `Draw` attributes for that target on the type are removed too. `invalidEdit`: an unknown id or any other edge kind (D-177).
- `addType` writes `[Position(x, y)]` and an empty `public` declaration: `class`, `abstract class`, `static class`, `interface`, `struct`, `record`, `record struct` or `enum`, with `{ }` as its body. It goes after the last top-level type, in that type's namespace (file-scoped, block or global), separated by a blank line; with no type in the file, at the end of the file (no namespace is added; a blank file is replaced). `using Csd;` is added if missing, as for every diagram attribute. A type named `Position` gets the qualified attribute (`[Csd.Position(…)]`, csd-syntax 4.1). `invalidEdit`: a name that is not a C# identifier (keywords and `@` included), or the name of a type with arity 0 already declared in that namespace (D-179, D-180). The result's `added` lists the new box's id.
- `deleteType` removes every part of the type in the file, with its attributes (layout, notes, `Hide`), doc comment and nested types. Every base-list entry of the other types that names the type or one of its nested types is removed as `removeBaseType` does (structural match as in csd-syntax 4.6: qualified, `global::` and aliases; type arguments ignored). Members, parameters, `Include` / `Exclude` patterns and other text naming the type are left as written; a namespace left empty stays (D-178). Nested types and delegates can be deleted too.
- `renameType` gives the type `box` the identifier `name` (D-183): on every partial part, its constructors (and a destructor), and every reference in the file that resolves to the type — base lists, member, parameter and return types, type arguments and constraints, `typeof`, `nameof`, `new`, casts, qualified names of its nested types, generic diagram attributes (`From<T>`, `To<T>`, `Draw<T>`) and their string forms (`nameof(T)`, `"T"`, `"T<U>"`), `using` alias targets, `using static`, and doc-comment `cref`s. Text that names another symbol with the same name (another type, a member, a namespace) is left as it is, as are comments, other string literals and `Include` / `Exclude` patterns. The type's type parameters and nested types keep their names. `invalidEdit`: an unknown box, a name that is not a C# identifier (keywords and `@` included), the current name, a name another type with the same arity already has in the same namespace or containing type, the name of a member of the containing type, the name of a member, nested type or type parameter of the type itself (CS0542, CS0694), and a rename that would change what another reference in the file resolves to (a reference to another type of that name would then bind to the renamed type, or a renamed reference to another type). Delegates and nested types can be renamed too. The result's `renamed` lists every id that changes, including: the type, its nested types and their members; members of other types whose ids name the type in a parameter type (`Order::AddLine(Product,int)`); the member edges and notes of all these members; type-level and nesting edges from or to the type; and notes owned by any of them.
- `setTypeParameters` gives the type `box` exactly the type parameters in `parameters` (T-0165): the kept ones (`from`, in their order), then new ones; an empty list makes it a type that is not generic. On every partial part it changes the type parameter list and the constraints; `out` and `in` stay.
  - *Renamed* (`name` differs from `from`): every use in the type follows (members, base list, constraints, nested types, `typeparam` and `typeparamref` in doc comments). A name that means something else there, such as a method's own `T`, is left as it is.
  - *Constraints* are written as given, one `where` clause per type parameter; absent or empty removes the clause. Unchanged constraints are left as written.
  - *References in the file* follow, found as for `renameType`. For a new type parameter they get `object`: `Repository<Order>` becomes `Repository<Order, object>`, `Repository` becomes `Repository<object>`. Inside the type, where it names itself with its own type parameters, the new one is passed on (`Node<T> Next` → `Node<T, U> Next`), and `cref`s get its name. For a removed one, the argument is dropped.
  - `invalidEdit`: an unknown box, an enum, an unknown `from`, another order, a name that is not a C# identifier or used twice, the name of the type, of its members or nested types, a name that already means something else inside the type, constraints C# does not allow (or in the wrong order), a removed type parameter still used inside the type (the message says where), and a type of that name with as many type parameters. `renamed` is as for `renameType`: the type's id contains the number of type parameters.
- `arrange` lays out `boxes` (type ids; every visible box when absent) with the layered layout (T-0110, ADR 0010): base types above derived types, a box's notes counted as part of it. It writes `Position` for each arranged box (on the host's grid when set) and removes `Draw`, `From` and `To` of every line with an end on an arranged box (D-193). The arranged boxes keep the top-left corner of their bounds; other boxes don't move, so a selection may end up over them (D-194). An empty `boxes` changes nothing. With a host grid, the gaps grow by one grid step so snapped boxes don't overlap. `invalidEdit`: an unknown box id.
- `batch` is applied in order, each edit to the text left by the previous one (ids are resolved again after each); the engine returns one non-overlapping `TextEdit[]` from the original text to the final text. If one edit fails, the whole batch fails with no edits.

### 5.3 Feedback while dragging

The canvas sends an edit only when a gesture ends (drop, end of a reroute). During the gesture it gives provisional feedback on its own: it moves the box and redraws attached edges as straight or simple orthogonal lines between the current anchors. The real geometry arrives with the next model.

---

## 6. Host ↔ Engine (JSON-RPC)

### 6.1 Transport

- The engine is started by the host as a child process: `dotnet Csd.Engine.dll` (framework-dependent, ADR 0003).
- JSON-RPC 2.0 over stdin/stdout with LSP-style framing (`Content-Length` headers). On .NET: `StreamJsonRpc`; on TypeScript: `vscode-jsonrpc`.
- stderr is for logs only; the host writes it to an output channel.
- The engine is **stateless**: every request carries the full document text. `.csd` files are small, and statelessness keeps the engine simple and restartable.
- Requests can be cancelled with `$/cancelRequest`. A newer `diagram/render` for the same document makes older ones obsolete; the host cancels them.

### 6.2 Methods

**`initialize`**

```ts
// params
{ protocolVersion: "0.1"; client: string }          // client: informational, e.g. "vscode", "visualstudio", "test"; any string is accepted
// result
{ protocolVersion: "0.1"; engineVersion: string; formatVersions: string[] }   // formatVersions: e.g. ["0.1"]
```

**`diagram/render`**

```ts
// params
interface RenderParams {
  uri: string;
  documentVersion: number;
  text: string;
  metrics: TextMetrics;          // from the canvas (8)
}
// result
interface RenderResult {
  documentVersion: number;       // echoed
  model?: DiagramModel;          // absent if the text cannot be read at all
  diagnostics: Diagnostic[];
}
```

**`diagram/edit`**

```ts
// params
interface EditParams {
  uri: string;
  documentVersion: number;
  text: string;
  metrics: TextMetrics;
  edit: CanvasEdit;
  settings: {
    typeLevelEdgeForm: "generic" | "string";   // app setting (app-decisions)
    grid?: number;                             // snap coordinates to this grid, if set
    jogThreshold: number;                      // route segments shorter than this count as zero (csd-syntax 4.7)
    minStub: number;                           // minimum length of a route's first segment (csd-syntax 4.7)
  };
}
// result
interface EditResult {
  documentVersion: number;       // echoed; the edits apply to this version's text
  edits: TextEdit[];             // non-overlapping, sorted by position
  renamed?: { from: string; to: string }[];  // ids changed by renameMember / editMember (the member, its edge, its notes) and renameType / setTypeParameters (the type, its nested types, their members, edges and notes)
  added?: string[];              // ids of new elements (addMember: the member and its edge; addType: the box)
}
```

After applying the edits, the host passes `renamed` to the canvas (7.1), which moves its selection to the new ids, and sends `added` as a `select` message after the edits were applied (D-156).

**`diagram/export`**

```ts
// params
{ uri: string; text: string; metrics: TextMetrics; format: "svg" | "mermaid" }
// result
{ content: string }   // svg: a standalone SVG file, drawn as the canvas draws it in the light theme (lines in a fixed dark grey, B-0003), no external references
                      // mermaid (T-0114): a Mermaid classDiagram of what the canvas shows, without layout (see below)
```

A text with syntax errors that still draws exports what the canvas shows; a text with nothing to draw gives `UnreadableText`.

Mermaid (D-196, D-197, D-202): the title as front matter; one `class Id["Name"]` per box, where `Id` is the type's own name (the whole box id when two boxes share it) with characters other than ASCII letters and digits replaced by `_` (and `T_` in front of a leading digit or a Mermaid keyword such as `note`); a stereotype (`<<interface>>`, `<<abstract>>`, `<<enumeration>>`, `<<record>>` …); the members of the box in UML style (visibility symbol, `$` static, `*` abstract) whatever `MemberStyle` says (members the member form can't edit, such as indexers and operators, as drawn but without accessor list and `;`); collapsed boxes without members. Lines: `<|--`, `<|..`, `-->`, `o--`, `*--`, `..>`, and `--` labelled `nested`, with multiplicities and role names. Notes become `note for Id` (on a type, member or line) or `note`. `<`, `>` and `"` are written as `#lt;`, `#gt;` and `#quot;`, which Mermaid shows as the characters.

**`csd/create`**, **`csd/addTypes`**, **`csd/update`** (conversion, csd-syntax 6.1-6.2)

The host collects and reads the `.cs` files; the engine only gets their texts.

```ts
interface SourceFile { path: string; text: string }   // path: for messages only

// csd/create: a new .csd from code (6.1)
// params
{ sources: SourceFile[] }
// result
{ text: string; diagnostics: Diagnostic[] }

// csd/addTypes: add the sources' types that the diagram does not have yet
// csd/update: update the diagram from code (6.2)
// params
interface ConvertParams { uri: string; documentVersion: number; text: string; sources: SourceFile[]; types?: string[] }  // types: csd/addTypes only, add just these (simple names or ids; T-0112)
// result
interface ConvertResult {
  documentVersion: number;       // echoed; the edits apply to this version's text
  edits: TextEdit[];             // non-overlapping, sorted; empty when nothing changes
  diagnostics: Diagnostic[];     // about the sources (empty range, the message names the file) or notes ("nothing to add")
}
```

`csd/addTypes` and `csd/update` on a text whose syntax errors break the tree fail with `unreadableText` (9.2).

**`csd/skeleton`** (csd-syntax 6.3, T-0116)

```ts
interface SkeletonParams { uri: string; text: string }
interface SkeletonResult {
  files: GeneratedFile[];        // one per top-level type, in file order; empty when the text has errors (D-199)
  diagnostics: Diagnostic[];     // the text's errors when it has any; otherwise empty
}
interface GeneratedFile {
  path: string;                  // relative, "/"-separated: "Shop/Orders/Order.cs"; "Order{T}.cs" when Order and Order<T> clash (D-200)
  text: string;                  // "\n" line ends
}
```

Every file gets the text's `using` directives except those of the `Csd` namespace (and `using System;` when it needs `NotImplementedException`), a file-scoped namespace and, after it, the `using` directives of the namespace blocks around the type; global usings go into the first file only. Two paths that differ only in case get `_2`. Diagram attributes are removed; methods, constructors, operators and destructors without a body (not abstract, extern, partial or in an interface) get `throw new NotImplementedException();`, indexer and event accessors `=> throw new NotImplementedException()`. Static, private and sealed interface members get a body too; a partial method with an access modifier loses `partial` and gets a body. A constructor of a class or record whose (non-generic) base is declared in the text without a parameterless constructor calls the base's first non-private constructor: a parameter of the same name and type is passed on, otherwise `default(T)!`; a class without constructors gets one (protected when abstract) (D-203).

**`shutdown`** (request) and **`exit`** (notification), as in LSP.

### 6.3 Diagnostics

```ts
interface Diagnostic {
  range: Range;
  severity: "error" | "warning" | "info";
  code: string;                  // "CSD0001", … (CSD0001–0099 Model, CSD0100–0199 Diagram, CSD0200–0299 Conversion); Roslyn syntax errors keep their own code, e.g. "CS1002"
  message: string;
}
```

Diagnostics cover syntax errors (csd-syntax 3.2) and all warnings and info messages defined in csd-syntax.md. The host shows them in the editor's problem list; the canvas shows a count and the messages.

---

## 7. Host ↔ Canvas (messages)

Messages are objects with a `type` property, sent with `postMessage`.

### 7.1 Host → Canvas

| `type` | Payload | Meaning |
|---|---|---|
| `model` | `{ documentVersion: number; model?: DiagramModel; diagnostics: Diagnostic[] }` | New render result. Without `model`, the canvas keeps the last model, greyed out, and shows the errors. |
| `editRejected` | `{ reason: "stale" \| "invalid"; message?: string }` | The last edit was not applied. The canvas drops its provisional state. |
| `select` | `{ ids: string[] }` | Select elements, e.g. after *Reveal in Diagram* from the code view. |
| `renamed` | `{ ids: { from: string; to: string }[] }` | Ids changed by the last edit (6.2 `renamed`); the canvas replaces them in its selection. |
| `theme` | `{ kind: "light" \| "dark" \| "highContrast" }` | Editor theme changed. The contract carries no colours: the canvas styles itself with the host's theme (in VS Code its CSS variables). |

### 7.2 Canvas → Host

| `type` | Payload | Meaning |
|---|---|---|
| `ready` | `{ metrics: TextMetrics }` | The canvas is loaded. The host replies with `model`. |
| `metricsChanged` | `{ metrics: TextMetrics }` | Font or zoom-independent metrics changed (e.g. settings). |
| `edit` | `{ documentVersion: number; edit: CanvasEdit }` | Apply a canvas edit (2.3). |
| `openAsCode` | `{ range?: Range }` | Reopen the document in the text editor, optionally at a range (e.g. *Go to Code* on a member). |
| `export` | `{ format: "svg" }` (`"mermaid"` reserved for after v1) | Export; the host asks for a file name and calls `diagram/export`. |
| `pullIn` | `{ box: string }` | *Add Referenced Type…* (T-0112): the host looks for the box's `references` in the workspace's `.cs` files, lets the user pick, and calls `csd/addTypes` with the chosen files and `types`. |

---

## 8. Text measurement

The engine computes box sizes, so it needs text widths. All diagram text uses **one monospace font**, which makes widths predictable: a line's width is its character count times `charWidth`.

```ts
interface TextMetrics {
  fontFamily: string;            // CSS font-family, e.g. "Consolas, 'Cascadia Mono', monospace"
  fontSize: number;              // px at 100 % zoom; default 11
  charWidth: number;             // measured by the canvas, e.g. 6.05 for Consolas 11 px
  lineHeight: number;            // default 16
  padding: number;               // inside a box, around the text; default 8
}
```

- The canvas measures `charWidth` with the real font at startup and sends it in `ready`.
- Box sizes are rounded **up to whole units** (a `Size` attribute is whole already). A box can be larger than its `Size` or its content if its qualifiers need the room (csd-syntax 5.1). With whole positions, box borders and anchor points (csd-syntax 4.6) are whole units, so routes are too, and lines that run along one path have exactly equal coordinates (the canvas and SVG export draw their shared part once, T-0105).
- Characters outside the font's fixed-width range (e.g. CJK, emoji) count as two characters.
- Tests and export without a canvas use the defaults above.

---

## 9. Versioning and errors

### 9.1 Versions

- **Protocol version** (this document, `"0.1"`) and **format version** (`.csd`, csd-syntax.md) are independent.
- `initialize` fails with `unsupportedProtocol` if the major versions differ. While the major version is 0, the minor version must match too.
- New optional properties may be added within a minor version. New required model properties may be added too when the engine, the host and the canvas ship together (one extension, D-109); a host or canvas from another release is not supported. The host and the canvas ignore unknown properties and unknown `type` / `kind` values. The engine is strict: it rejects unknown properties, unknown or missing `kind` values, property names in another case and numbers sent as strings (`invalidEdit` for edits, JSON-RPC invalid params otherwise), because it always ships together with the host and a mismatch is a bug. Enum values are the one leniency: the engine matches them case-insensitively, but senders must use the camelCase values.

### 9.2 JSON-RPC errors

| Code | Name | When |
|---|---|---|
| -32010 | `unsupportedProtocol` | Protocol version mismatch (`initialize`) |
| -32011 | `unreadableText` | `diagram/edit`, `csd/addTypes` or `csd/update` on text that has no model (syntax errors break the tree) |
| -32012 | `invalidEdit` | Unknown id, or an edit that does not apply to the element (5.2) |
| -32800 | `requestCancelled` | Cancelled with `$/cancelRequest` |

The engine's own codes start at -32010: StreamJsonRpc uses -32000..-32004 for its own errors, so a .NET host would misread them.

---

## 10. Fixtures and parallel work

Shared fixtures make the three components testable without each other:

```
tests/fixtures/
  <name>.csd                  input
  <name>.model.json           expected RenderResult for default metrics (8)
  <name>.edits.json           list of { edit: CanvasEdit, expected: string }  (expected = text after the edit)
```

| Component | Develops and tests against |
|---|---|
| **Engine** | Golden tests: `.csd` → `.model.json`, and `.csd` + edit → expected text. The `.model.json` files are generated by the engine and reviewed by hand when they change. |
| **Canvas** | A plain browser page that loads any `.model.json`, logs the `CanvasEdit`s it would send, and can simulate `model` / `editRejected` messages. No editor and no engine needed. |
| **Host** | A stub engine that returns fixture models, and the real canvas. |

The first fixture is [tests/fixtures/AbstractFactory](../tests/fixtures/README.md) (from `examples/AbstractFactory`); [AbstractFactory.svg](../examples/AbstractFactory/AbstractFactory.svg) shows the expected drawing.

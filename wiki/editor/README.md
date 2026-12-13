[← CSD wiki](../README.md)

# Working with Diagrams

How to do things on the canvas, grouped by what you work on. Most actions are in the **right-click menu** of the thing you want to change. Every change is one VS Code undo step (`Ctrl+Z`).

For a one-page list of gestures, see [Mouse and Keyboard](../shortcuts/README.md).

**On this page:** [Moving around](#moving-around) · [Types (boxes)](#types-boxes) · [Members](#members) · [Lines](#lines) · [Notes](#notes) · [Hiding things](#hiding-things) · [Diagram settings](#diagram-settings) · [Exporting](#exporting)

---

## Moving around

| To… | Do this |
|---|---|
| pan | scroll, or drag with the middle or right mouse button |
| zoom | `Ctrl` + scroll |
| see the whole diagram | `Ctrl+0`, or right-click the background → **Fit to Window** |

## Types (boxes)

### Add a type

Click a kind in the palette at the top, click the diagram, type a name, press `Enter`.

- **+ Class**, **+ Interface**, **+ Enum** are the common ones.
- **+ Other** has abstract class, static class, struct, record and record struct.
- `Esc` cancels.

### Rename a type

Double-click the box's name, or right-click → **Rename…**. All references to the type in the file are renamed too: member types, base types, attributes. If the name is already taken, the popup tells you.

### Change what kind of type it is

Right-click → **Kind** → class, abstract class, static class, interface, struct, record, record struct. Right-click → **Accessibility** changes `public` / `internal` / ….

### Move and resize

- Drag the box to move it. This writes `[Position(x, y)]`.
- To move several boxes at once, drag a rectangle around them on the background (or `Ctrl`+click them), then drag one of them. Their notes and the lines between them go along; one `Ctrl+Z` undoes it all.
- Select it and drag the small square at the bottom-right corner to resize it. Right-click → **Reset Size** goes back to "fit the content".

### Arrange automatically

- Right-click the background → **Arrange All** (or **CSD: Arrange All** in the Command Palette) lays out every box in layers: base types above the types that derive from them. Notes move with their box.
- Select two or more boxes, right-click one of them → **Arrange Selection** does the same for those boxes only; they stay around where they were.
- Arranging writes `[Position(x, y)]` for each box and forgets the hand-drawn routes and fixed ends of their lines, so the lines are drawn fresh. One `Ctrl+Z` undoes it all.

### Colour, collapse

- Right-click → **Colour** to pick a fill colour.
- Right-click → **Collapse** shows only the header. **Expand** brings the members back.

### Delete a type

Select it and press `Delete`, or right-click → **Delete Type**. Its members and the lines to it go too.

## Members

### Add a member

Hover over the box and click the **+** on its bottom edge (or on a compartment), or right-click → **Add Member…**.

The member form offers the kinds that fit the type:

| Kind | You fill in |
|---|---|
| Field | name, type, access, static |
| Property | as a field, plus the accessors: `{ get; set; }`, `{ get; }` or `{ get; init; }` |
| Method | name, return type, parameters, access, static, and virtual / override (abstract in abstract classes) |
| Constructor | access and parameters (the name is always the type's name) |
| Event | name, delegate type |
| Enum literal | name (only in enums) |

The form shows a preview of the C# line it will write. `Enter` saves, `Esc` cancels.

### Edit or delete a member

- Double-click the member line to edit it in the same form.
- Select the line and press `Delete`, or right-click → **Delete Member**.

### Rename a member drawn as a line

A property like `Customer Buyer` is drawn as a line, not as a text row (see [How Relationships Are Drawn](../relationships/README.md)). Double-click its **role name** (`+ Buyer`) or its **multiplicity** next to the line. The popup changes the name and the multiplicity: `1`, `0..1` or `*`. CSD rewrites the C# type for you (`Customer`, `Customer?`, `List<Customer>`).

## Lines

### Draw a new line

Hover over a box, then drag the small **circle** on the right of its header onto another box. The menu shows only the kinds that are possible between those two types:

| Kind | What CSD writes |
|---|---|
| Association, Aggregation, Composition | a new property of the target type (you name it) |
| Inheritance | the target becomes the base class (or base interface) |
| Implements | the target interface is added to the base list |

### Change a line's kind

Right-click the line → **Association**, **Aggregation**, **Composition** or **No Edge** (the member is then listed in the box instead of drawn).

### Reshape a line

Lines are always made of horizontal and vertical segments.

| To… | Do this |
|---|---|
| move a segment sideways | drag it |
| move a corner | drag the corner |
| add a step | `Alt`-drag a segment (or double-click and drag) |
| remove a corner | double-click the corner |
| move where the line meets a box | drag the line end along the box edge |
| make the line automatic again | right-click → **Reset Route** (or double-click the line) |

**Reset Start** / **Reset End** let CSD choose the attach point again.

### Remove a line

- An association line is a member: select it and press `Delete` (the property is removed).
- An inheritance line: select it and press `Delete`, or right-click → **Remove Base Type**.

## Notes

- **Free note:** right-click the background → **Add Note…**.
- **Note on a type or member:** right-click it → **Add Note…**. A dashed line connects them, and the note moves with the box.
- Drag a note to move it. Right-click → **Edit Note…** / **Delete Note**, or select it and press `Delete`.

## Hiding things

Hiding keeps the code but takes it off the picture.

- Right-click a box → **Hide**, or a member → **Hide Member**.
- To bring something back: right-click the background (for types) or the box (for members) → **Show *name***.

## Diagram settings

Right-click the background → **Diagram Settings…**:

| Setting | What it does |
|---|---|
| Title | the diagram's title |
| Member style | `+ Name : string` (UML) or `+ string Name` (C#) |
| Dependencies | which dashed "uses" lines to show (method parameters, return types, …) |
| Include / Exclude | which namespaces and types **Update from Code** brings in |

## Exporting

Right-click the background → **Export as SVG…**, or the button in the editor title bar. The SVG looks the same as the canvas and works in browsers, wikis and slide decks.

**Export as Mermaid…** (same places) writes the diagram as a Mermaid `classDiagram`: save it as a `.mmd` file or copy it to the clipboard. GitHub, GitLab and many wikis draw Mermaid in Markdown, inside a ` ```mermaid ` block. Mermaid lays the diagram out itself, so your positions and line routes are not kept; hidden types stay out, and folded boxes have no members.

## Going to the code

- Right-click a box or member → **Go to Code** jumps to its line in the text.
- **Open as Code** (editor title bar) shows the whole file as text. In the text, **Reveal in Diagram** goes back.

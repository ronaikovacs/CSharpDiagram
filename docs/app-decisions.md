# CSD tool — App decisions

> Status: **Draft** · Decisions for the first version of the app that edits and renders `.csd` files.
> The file format (version 0.1) is specified in [csd-syntax.md](csd-syntax.md). How the components talk to each other is specified in [diagram-contract.md](diagram-contract.md). Architecture decisions with their options are recorded as ADRs in [adr/](adr/README.md); the v1 scope is in [vision.md](vision.md).

## Decided

| Topic | Decision |
|---|---|
| Hosts | **Editor extensions, VS Code first.** The first host is a VS Code extension. A Visual Studio extension follows and reuses the engine and the canvas; only its host layer is new (C#, classic in-process VSSDK, canvas shown in WebView2). No standalone desktop app. |
| Editor | **Diagram by default, code on request.** A `.csd` opens as a diagram (VS Code: custom text editor registered as default for `*.csd`; Visual Studio: editor factory). The code view is the editor's normal text editor, opened with "Open With… / Reopen Editor With…" or *Open as Code* on the canvas. No side-by-side view. |
| Editing model | **Two-way, through the text.** Both views work on the same document. Dragging a box or edge on the canvas changes `Position`, `Draw`, `From`, `To` etc. in the text; editing the text re-renders the diagram. Undo, save and dirty state are the editor's own. |
| Architecture | **Engine + canvas + host.** A .NET engine process (parsing, layout, routing, edits), a canvas in a webview (drawing, interaction) and a thin host per editor. Contract: [diagram-contract.md](diagram-contract.md). |
| Engine | **One .NET 10 process for both editors** (framework-dependent; runtime via the .NET Install Tool, [ADR 0003](adr/0003-engine-dotnet10-framework-dependent.md)). VS Code and Visual Studio start the same engine and talk to it over the same JSON-RPC contract, so both behave the same. Csd.Core is not loaded into Visual Studio's process, which avoids conflicts with the Roslyn version Visual Studio ships. Visual Studio's live Roslyn workspace may be used later, only for adding types from the open solution. |
| Canvas | **TypeScript + plain SVG, no diagram library.** The same canvas files run in the VS Code webview and in Visual Studio's WebView2. Diagram libraries bring their own model and routing, which would duplicate the engine's. The TypeScript contract types are generated from the C# records, so there is one definition. The canvas follows the editor's colour theme; the host sends the theme colours. Rejected: Blazor WebAssembly (loads the .NET runtime in both editors; in-process Visual Studio extensions run on .NET Framework 4.8, so no native `BlazorWebView`), native WPF in Visual Studio (a second canvas to maintain). |
| Route editing | **Orthogonal routes, edited by dragging.** Drag a segment to move it sideways; drag a corner to move both its segments; Alt-drag (or double-click and drag) a point on a segment to insert a step with two new corners; double-click a corner to straighten it; drag the automatic last part to make it explicit; drag a line end along a box side to change `From` / `To`. The engine writes routes in canonical form ([csd-syntax.md 4.7](csd-syntax.md#47-edge-routing-draw)). Settings: jog threshold (default 4 units, or the grid size if a grid is set) and minimum stub length (default 10 units). Diagonal lines are not supported in 0.1. |
| Text rewriting | **Minimal edits.** A canvas change rewrites only the affected attribute in place. The user's formatting, comments and attribute order are kept. |
| Auto-layout | **On demand.** Types without `Position` are placed in a simple grid in a free area. An "auto-arrange" command applies a layered layout (base types above derived types). |
| Persisting layout | **Only when edited.** Auto-placed boxes get no `Position` until the user moves them. |
| Export | **SVG in v1.** Mermaid `classDiagram` later (it loses layout metadata). |
| Command-line tool | **Later.** The core (parser, model, edge derivation, conversions) is a library with no UI dependency, so a `dotnet` CLI can be added without changes. |
| Attribute library | **Yes.** A source file / NuGet package defining all diagram attributes (namespace `Csd`), for IntelliSense when a `.csd` is opened in an IDE. |
| Create .csd | **From the context menu.** Right-clicking a `.cs` file or a folder (VS Code Explorer, Visual Studio Solution Explorer) offers *Create .csd*. It converts the code as in [csd-syntax.md 6.1](csd-syntax.md#61-c--csd-create): bodies, initializers and real attributes removed, records expanded. It adds `using Csd;`, `[diagram: Version("…")]` and an `Include` for the namespaces found. A save dialog asks where to put the file; it starts in the folder of the clicked item, with the item's name as the suggested file name (`Orders.cs` → `Orders.csd`, folder `Orders` → `Orders.csd`). |
| Add to diagram | **Drop or command.** Dropping `.cs` files or folders onto an open diagram adds their types at the drop point. In VS Code, a drop from the Explorer reaches the diagram only while Shift is held (otherwise VS Code opens the file), so there is also an *Add to Diagram* command on `.cs` files and folders, which adds to the active `.csd`. Types already in the diagram are left as they are; *update from code* ([csd-syntax.md 6.2](csd-syntax.md#62-c--csd-update)) refreshes them. |
| Code view language support | **`csd` language with an embedded C# grammar** for v1: C# colouring, no spurious C# errors, engine diagnostics in the Problems panel ([ADR 0008](adr/0008-code-view-csd-language.md)). **Later:** a language server with completion, hover and diagnostics while typing, in the same engine process. |
| Format version | Optional `[diagram: Version("…")]`, written by the tool. |
| Type-level edge form | **App setting.** Chooses whether new type-level edge attributes (`Draw<T>`, `From<T>`, `To<T>`) are written in the generic form (default, C# 11+) or the string form (`Draw(nameof(T), …)`, for C# < 11). Existing attributes keep the form they are written in. See [csd-syntax.md 4.4](csd-syntax.md#44-type-level-edges-base-types-and-dependencies). |

## Not decided yet

| Topic | Options | Suggestion |
|---|---|---|
| Project loading | Files and folders are parsed directly (decided, see *Create .csd*). Open: whether to also load `.csproj` / `.sln` via MSBuild for exact type resolution | Later, when name resolution across files is not good enough. In Visual Studio, use the live Roslyn workspace instead. |

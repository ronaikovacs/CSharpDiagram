# Phase 09 — Module: Conversion

> Code: `Csd.Core.Conversion` + commands in `packages/vscode` · Status: **done** · Signed off by the user on 2026-12-08 (all tasks done; contract written 2026-12-07 in an unattended run; decisions D-69..D-78 are the user's to review, see the [night report](../reports/2026-12-08-night.md)).

## Goal

Create and update `.csd` files from C# code: *Create .csd*, *Add to Diagram* (command; drop postponed, spike T-0005) and *Update from Code*.

## Entry criteria

- Phase 01 signed off; dependencies done: Contracts, Model; the engine host (06) and the VS Code extension (08) for wiring.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** reading `.cs` files and folders (no project loading); csd-syntax 6.1 conversion (strip bodies, initializers and real attributes, expand records and primary constructors, merge partials, keep doc comments); adding `using Csd;`, `Version` and `Include`; *Add to Diagram* inserting types without `Position` (placed by auto-layout); 6.2 update (match by qualified name and member signature, keep attributes); the Service methods, JSON-RPC requests and contract additions for these (decided at phase start); VS Code commands, Explorer menus (multi-select), save dialog. No drop handling in v1 (spike T-0005). Decided at phase start: where *Update from Code* finds the `.cs` sources (the `.csd` has only `Include` patterns and the engine is stateless: workspace scan, a stored folder, or a prompt), and whether *Add to Diagram* without an active diagram asks with a quick pick of open `.csd` files (the current `package.json` `when` clause hides it instead).
- **Out:** skeleton generation (6.3, later); project loading (later).

**Depends on:** Conversion module: Contracts, Model. Wiring: Service (phase 06) and `packages/vscode` (phase 08).

**Owned data:** None (stateless).

**Key interfaces (names, detailed at phase start):** `CsdGenerator` (create), `CsdUpdater` (update / add types), engine requests `csd/create`, `csd/addTypes`, `csd/update` (names final at phase start).

**Rough scope:** Medium.

**Acceptance criteria (high level)**

- *Create .csd* on `examples/AbstractFactory/AbstractFactory.cs` produces a `.csd` equivalent to the example (modulo diagram attributes).
- *Add to Diagram* on a `.cs` file or folder adds its types to the active diagram; types already present are unchanged.
- *Update from Code* keeps all diagram attributes of matched types and members (csd-syntax 6.2 rules tested).

## Contract

Written 2026-12-07 at the start of the phase, during an unattended run: the user has not approved it yet. Decisions D-69..D-78 below; each can be overturned.

**Flow.** The host collects `.cs` files and reads them; the engine (stateless, D-69) gets their texts, never paths to read. Three engine requests, one per command:

| Command (host) | Engine request | Result |
|---|---|---|
| *Create .csd* (Explorer: `.cs` files, folders) | `csd/create` | the text of a new `.csd`; the host asks where to save it |
| *Add to Diagram* (Explorer: `.cs` files, folders) | `csd/addTypes` | text edits for the target diagram (D-73) |
| *Update from Code* (diagram title bar, palette) | `csd/update` | text edits for the diagram; sources = the workspace's `.cs` files (D-70) |

### Contract records (`Csd.Core.Contracts`, generated into `@csd/contract`)

```csharp
public sealed record SourceFile(string Path, string Text);                       // Path: for messages only
public sealed record CreateParams(IReadOnlyList<SourceFile> Sources);
public sealed record CreateResult(string Text, IReadOnlyList<Diagnostic> Diagnostics);
public sealed record ConvertParams(string Uri, int DocumentVersion, string Text, IReadOnlyList<SourceFile> Sources);   // csd/addTypes, csd/update
public sealed record ConvertResult(int DocumentVersion, IReadOnlyList<TextEdit> Edits, IReadOnlyList<Diagnostic> Diagnostics);
```

A conversion diagnostic about a source file has an empty range (0,0) and names the file in its message. Severities: `warning` (a source file with syntax errors, read as far as possible; a type declared twice without `partial`, the first wins) and `info` (no types found; nothing to add; the diagram is already up to date). `csd/addTypes` and `csd/update` on a `.csd` whose syntax errors break the tree: error `UnreadableText` (-32011), as `diagram/edit`.

### Public types (`Csd.Core.Conversion`)

```csharp
public static class CsdGenerator              // 6.1
{
    public static CreateResult Create(IReadOnlyList<SourceFile> sources, CancellationToken ct = default);
}

public static class CsdUpdater                // 6.2
{
    public static ConversionOutcome AddTypes(string csdText, IReadOnlyList<SourceFile> sources, CancellationToken ct = default);
    public static ConversionOutcome Update(string csdText, IReadOnlyList<SourceFile> sources, CancellationToken ct = default);
}

public sealed record ConversionOutcome(IReadOnlyList<TextEdit> Edits, IReadOnlyList<Diagnostic> Diagnostics, bool Unreadable = false);
```

Internals (`Csd.Core.Conversion.Internal`): `CodeReader` (parse the sources, merge partials by qualified name, collect usings), `Stripper` (6.1 steps 3-4 for one type), `CsdWriter` (text of usings, file attributes, namespaces, types), `TypeFilter` (`Include` / `Exclude` patterns), `Merger` (6.2 rules on the parsed `.csd`), `TextDiff` (one minimal edit from old and new text). Matching uses the element ids of diagram-contract 3.2: the stripped code is parsed with `CsdParser` (Model), so type and member ids are computed the same way on both sides. No GoF pattern is needed beyond Roslyn's visitor.

**Depends on:** Contracts, Model (as in architecture.md); Roslyn.

### Decisions

| Id | Decision | Affects |
|---|---|---|
| D-69 | Three engine requests `csd/create`, `csd/addTypes`, `csd/update` (records above). The host reads the `.cs` files and sends their texts; the engine never reads the disk (stateless, works the same for remote workspaces). | Contract, Service, Engine, VS Code |
| D-70 | *Update from Code* sends every `.cs` file of the `.csd`'s workspace folder (the `.csd`'s own folder when it has none), without `bin`, `obj`, `node_modules` and `.git`; at most 5000 files (more: a warning, the first 5000). The engine selects the types (D-71). | VS Code |
| D-71 | Scope of *Update from Code*: types matched by `Include` minus `Exclude`; a file without `Include` updates only the types already in the diagram and removes none. With `Include`, in-scope diagram types not found in the code are removed (with their attributes and the type-level edge attributes pointing at them); diagram types out of scope are left as they are, so hand-drawn types survive. | Conversion |
| D-72 | *Add to Diagram* adds every type of the chosen files that is not in the diagram yet. If the file has `Include` patterns, each added type not matched by them gets an `Include("Ns.Type")`, so a later *Update from Code* keeps it. | Conversion |
| D-73 | *Add to Diagram* is always in the Explorer menu for `.cs` files and folders. Target: the active diagram; else the only open `.csd`; else a quick pick of the open `.csd` files; none open: a message. | VS Code |
| D-74 | *Update from Code* text: a matched type or member gets its declaration from the code and keeps its own attribute lists (diagram and hand-written); kept members stay where they are (also in their partial part), new members go to the end of the first part, new types to the end of their namespace (a file-scoped namespace becomes a block namespace when a type of another namespace is added). The result is one minimal text edit (common start and end left out). | Conversion |
| D-75 | Layout of a created file: `using Csd;`, then the sources' usings (deduplicated, sorted, `System` first), `[diagram: Version("0.1"), Include(...)]` with one `Ns.*` per namespace (types of the global namespace by name), then one file-scoped namespace if there is exactly one namespace and no global types, else block namespaces; types in source order (files sorted by path); 4-space indents; a blank line between types, and before a member that has a doc comment or is of another kind than the previous one. | Conversion |
| D-76 | Stripping details beyond 6.1: `const` fields and enum members keep their values (a `const` without a value is a syntax error); default parameter values are kept; `async`, `partial` (on methods) and `extern` are dropped; preprocessor directives and non-doc comments, static constructors and destructors are dropped; a property with an expression body becomes `{ get; }`; an event with accessors becomes a field-like event (an explicit interface event keeps `add; remove;` without bodies). | Conversion |
| D-77 | A `const` value is not implementation: the Model no longer warns about it (csd-syntax 3.2 updated). Found in the T-0050 review. | Model, Conversion |
| D-78 | *Update from Code* sits in the diagram title bar's `...` menu and the palette, not as a title-bar button (keeps the title bar to *Open as Code*). | VS Code |

## Tasks

| Id | Title | Depends on |
|---|---|---|
| [T-0049](../tasks/T-0049-conversion-contract.md) | Contract records, diagram-contract 6.2, generated TypeScript | — |
| [T-0050](../tasks/T-0050-create-csd.md) | `CsdGenerator`: create a `.csd` from code (6.1) | T-0049 |
| [T-0051](../tasks/T-0051-update-and-add.md) | `CsdUpdater`: add types and update from code (6.2) | T-0050 |
| [T-0052](../tasks/T-0052-conversion-engine.md) | Service methods and engine requests | T-0051 |
| [T-0053](../tasks/T-0053-conversion-commands.md) | VS Code commands: Create .csd, Add to Diagram, Update from Code | T-0052 |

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
- `dotnet build`, `dotnet test`, `npm run typecheck`, `npm run build`, `npm test` pass; architecture tests pass.
- Specs updated where the implementation clarified them.
- User sign-off.

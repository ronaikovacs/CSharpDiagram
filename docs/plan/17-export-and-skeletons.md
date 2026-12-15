# Phase 17 — Mermaid export and C# skeletons

> Code: `Csd.Core.Export`, `Csd.Core.Conversion`, `Csd.Core.Service`, `packages/vscode` (commands) · Status: **signed off** 2026-12-15 (released in v0.6.0)

## Goal

Get diagrams out of CSD in the two remaining forms the spec names. Both are engine features behind a command, so Visual Studio reuses them.

## Entry criteria

- Phase 16 signed off (or phase 15, if the user moves this phase up: it does not depend on 16).

## Scope

| # | Item | Source |
|---|---|---|
| 1 | **Export as Mermaid**: a `classDiagram` with the types, members and relationships (layout is lost, as Mermaid lays out itself). Written to a `.mmd` file or copied to the clipboard. | app-decisions *Export*, vision ("later") |
| 2 | **Generate C# skeleton**: one compilable `.cs` file per top-level type, in a folder the user picks. | csd-syntax 6.3 (specified, not built) |

## Contract (detailed 2026-12-13)

- `diagram/export` accepts `format: "mermaid"` (`ExportFormat.Mermaid`, reserved since v1): `content` is a Mermaid `classDiagram` built from the `DiagramModel`, in `Csd.Core.Export` (no new module dependency). Canvas → host `export { format: "mermaid" }`.
- New engine method `csd/skeleton { uri: string; text: string }` → `{ files: GeneratedFile[]; diagnostics: Diagnostic[] }`, `GeneratedFile { path: string; text: string }` (path relative, `/`-separated). Public in `Csd.Core.Conversion`: `SkeletonGenerator.Generate(text)`; `CsdService.Skeleton`. Conversion already uses Roslyn and depends on Contracts and Model, so no new dependency.
- Host commands *Export as Mermaid* (editor title, palette, background menu) and *Generate C# Skeleton…* (editor title, palette, Explorer menu on `.csd`).

## Tasks

| Task | What | Depends on |
|---|---|---|
| [T-0114](../tasks/T-0114-mermaid-export-engine.md) | Engine: Mermaid `classDiagram` export | — |
| [T-0115](../tasks/T-0115-mermaid-export-ui.md) | Host and canvas: *Export as Mermaid* (file or clipboard) | T-0114 |
| [T-0116](../tasks/T-0116-skeleton-engine.md) | Engine: `.csd` → C# skeleton (csd-syntax 6.3) | — |
| [T-0117](../tasks/T-0117-skeleton-ui.md) | Host: *Generate C# Skeleton…* into a folder | T-0116 |
| [T-0118](../tasks/T-0118-phase-17-end-to-end.md) | Check in VS Code, release 0.6.0 (user) | all |

## Decisions (approved 2026-12-13)

| # | Decision | Module |
|---|---|---|
| D-196 | Mermaid exports what the canvas shows: hidden types and members are left out, collapsed boxes keep their members (Mermaid has no collapse), member lines are written in UML style whatever `MemberStyle` says (Mermaid's own syntax). Notes on types become `note for`, free notes `note`. | Export |
| D-197 | Mermaid class ids are the box ids with characters Mermaid rejects replaced by `_`; the label (`class Id["Order<T>"]`) shows the drawn name; namespaces are not written (Mermaid's `namespace` blocks render poorly on GitHub). | Export |
| D-198 | *Export as Mermaid* asks *Save as .mmd file* or *Copy to clipboard* (a quick pick); the file goes next to the `.csd` by default, as SVG export does. | host |
| D-199 | A skeleton is generated only from a `.csd` without errors (warnings are fine); with errors the host shows them and writes nothing. Every file gets the `.csd`'s `using` directives except `using Csd;`. | Conversion, host |
| D-200 | Two types that map to the same file (`Order` and `Order<T>`) get `Order.cs` and `Order{T}.cs`; nested types stay inside their containing type. | Conversion |
| D-202 | Collapsed boxes are exported without members (the model has none for them; it matches the canvas), instead of D-196's "keep their members". Class ids are the type's own name when unique (D-197 refined, easier to read). Generics are written with `#lt;`/`#gt;`: Mermaid 11 drops raw `<` and its `~T~` fails on nested generics and labels. Night decision. | Export |
| D-203 | A skeleton constructor whose base class (declared in the file) has no parameterless constructor calls the base's first constructor, passing parameters of the same name and type and `default(T)!` for the rest; otherwise the generated code would not compile. Night decision. | Conversion |
| D-201 | The host asks for the output folder (default: the `.csd`'s folder); if files exist, one modal question: *Overwrite* or *Cancel*, with the count. Written as one workspace edit. It can't be undone: Explorer Undo only covers the Explorer's own actions (corrected 2026-12-15 in T-0118). | host |

## Exit criteria

- Mermaid output renders on GitHub for both examples; generated skeletons of both examples compile.
- Checked by the user; release 0.6.0 with their go-ahead.

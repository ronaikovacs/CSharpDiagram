# Phase 20 — Visual Studio: commands and public release

> Code: `src/Csd.VisualStudio`, `.github/workflows`, docs and wiki · Status: **signed off 2026-12-22 (M14)**; all tasks done, 1.1.0 published for both editors

## Goal

Bring the Visual Studio extension on par with VS Code and publish both under one version (planned: 1.1.0).

## Entry criteria

- Phase 19 signed off.

## Scope

1. **Solution Explorer:** *Create .csd*, *Add to Diagram* and *Update from Code* on `.cs` files, folders and projects; *Generate C# Skeleton…* on `.csd` files.
2. **Diagram and code view:** *Export as SVG*, *Export as Mermaid*, *Arrange All*, *Add Referenced Type*, *Reveal in Diagram*, *Restart Engine*.
3. **Marketplace page:** description, icon, screenshots from Visual Studio, licence, third-party notices, privacy note.
4. **Wiki:** installation and the places where Visual Studio differs.
5. **Release workflow** for both extensions from one tag ([ADR 0013](../adr/0013-one-version-for-both-extensions.md)), without a stored token.

## Settled at the start (2026-12-21)

| Topic | Result |
|---|---|
| Publishing without a token | `VsixPublisher.exe publish … -oidc` works with the copy in the `Microsoft.VSSDK.BuildTools` 18.13 package, which CI already restores. Visual Studio 18.13 has it too. (Not so at the first release: 18.13 was refused, so a script pins 18.12.1606 and exchanges the token itself, T-0149.) |
| First upload | The documentation says `publish` creates the listing when it does not exist yet, so no hand upload is planned. If the Marketplace refuses it, the user uploads 1.1.0 by hand once. |
| Publisher policy | The trusted publishing policy names the publisher, this repository and `release.yml`, not an extension. The user checks that it is still there; no change expected. |
| New files in projects | An SDK-style project picks up a new file by folder. For an older project, the host adds the file to the project whose folder it is in, wherever the `.csd` is (B-0002), with `ProjectItems.AddFromFile`, which keeps the file in place and adds its folders. |
| Marketplace name | Display name `C# Diagram (CSD)` (as VS Code), internal name `csd-visualstudio`; approved by the user 2026-12-21. |
| Where the commands go | Visual Studio has no editor title bar: the diagram commands go into the document tab's context menu and an *Extensions → CSD* menu. *Reveal in Diagram* goes into the code view's context menu, and the conversion commands into Solution Explorer's context menus for files, folders and projects. Every command also has a name, so Feature Search finds it. |

## Contract (2026-12-21)

No engine, contract or canvas change: the engine already serves `csd/create`, `csd/addTypes`, `csd/update`, `csd/skeleton` and `diagram/export` (diagram-contract 6) for VS Code.

| Part | Responsibility | Tested by |
|---|---|---|
| `CsdCommands.vsct` | Command table: the commands, their menus and names | packaging test (the commands are in the VSIX) |
| `EngineClient` | Adds `CreateAsync`, `AddTypesAsync`, `UpdateAsync`, `SkeletonAsync`, `ExportAsync`, and `Reset` for *Restart Engine* | engine tests on the example |
| `Conversion` (new, port of `conversion.ts`) | Pure helpers: target choice, file limits, safe paths, suggested names, overwrite question | unit tests (same cases as `conversion.test.ts`) |
| `ConversionCommands` | Create .csd, Add to Diagram, Update from Code, Add Referenced Type, Generate C# Skeleton: Solution Explorer selection → engine → buffer edits or new files | unit tests behind ports; user check |
| `DiagramCommands` | Export as SVG / Mermaid (save dialog), Arrange All, Reveal in Diagram, Open as Code | unit tests behind ports; user check |
| `ProjectFiles` (port) | Adds new files to an older (non-SDK) project | user check |
| `release.yml` | One tag builds and publishes both extensions with OIDC and attaches both VSIX files to the GitHub release | the release itself |

Patterns: Command (each VS command is a small handler over the same engine Facade), Adapter (Solution Explorer selection, dialogs and project behind ports, as in phase 19).

## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0141](../tasks/T-0141-vs-command-table.md) | Command table, engine calls, Restart Engine | — |
| [T-0142](../tasks/T-0142-vs-conversion-commands.md) | Create .csd, Add to Diagram, Update from Code, Add Referenced Type | T-0141 |
| [T-0143](../tasks/T-0143-vs-skeleton.md) | Generate C# Skeleton | T-0142 |
| [T-0144](../tasks/T-0144-vs-diagram-commands.md) | Export as SVG / Mermaid, Arrange All, Reveal in Diagram | T-0141 |
| [T-0145](../tasks/T-0145-vs-marketplace-page.md) | Marketplace page and publish manifest | T-0144 |
| [T-0146](../tasks/T-0146-vs-wiki.md) | Wiki: Visual Studio | T-0144 |
| [T-0147](../tasks/T-0147-release-both.md) | Release workflow for both extensions | T-0145 |
| [T-0148](../tasks/T-0148-vs-phase-20-check.md) | Check the release VSIX (user) | T-0142..T-0147 |
| [T-0149](../tasks/T-0149-release-1-1-0.md) | Release 1.1.0 (user's go-ahead) | T-0148 |

Agents: as in phase 19 (implementer, a separate reviewer per PR, green CI before merge). T-0142 and T-0144 touch different files and may run in parallel.

## Exit criteria

- Every VS Code command has its Visual Studio counterpart, or a documented reason why not.
- The user has checked the release VSIX.
- With the user's go-ahead: both extensions published under the same version, and the Visual Studio one installed from the Marketplace.

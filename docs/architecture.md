# CSD — Architecture

> Status: **Draft** · How the code is structured. Decisions are recorded in [adr/](adr/); the message contract is [diagram-contract.md](diagram-contract.md).

## Overview

Three components, each replaceable on its own ([ADR 0001](adr/0001-engine-canvas-host-architecture.md)):

```
 ┌──────────────────────────┐ postMessage ┌──────────────────────────┐ JSON-RPC/stdio ┌───────────────────────────┐
 │ Canvas                   │ ◄─────────► │ Host                     │ ◄────────────► │ Engine                    │
 │ packages/canvas          │             │ packages/vscode          │                │ src/Csd.Engine (process)  │
 │ TypeScript + SVG         │             │ TypeScript, VS Code API  │                │ src/Csd.Core (library)    │
 │ draws, handles gestures  │             │ owns the document        │                │ parse, layout, rewrite    │
 └──────────────────────────┘             └──────────────────────────┘                └───────────────────────────┘
```

- **The text is the only source of truth.** The canvas never changes the diagram directly (diagram-contract 2.3).
- **The engine computes all geometry** and is stateless ([ADR 0004](adr/0004-json-rpc-stateless-engine.md)).
- **The canvas is plain TypeScript + SVG** ([ADR 0005](adr/0005-canvas-typescript-svg.md)), reused later in Visual Studio's WebView2.
- **A second host, for Visual Studio 2026, is planned** (phases 19 and 20, [ADR 0011](adr/0011-visual-studio-host.md)): `src/Csd.VisualStudio`, C#, in its own solution. It uses the same engine process and canvas, finds .NET itself ([ADR 0012](adr/0012-dotnet-runtime-in-visual-studio.md)) and shares the version with VS Code ([ADR 0013](adr/0013-one-version-for-both-extensions.md)).

## Repository layout

```
Csd.slnx                      .NET solution
Directory.Build.props         shared .NET settings (net10.0, nullable, warnings as errors, analyzers)
Directory.Packages.props      central NuGet versions
src/Csd.Core/                 engine library: all modules as namespaces (below)
src/Csd.Engine/               engine process: JSON-RPC server over Csd.Core.Service (net10.0, framework-dependent, ADR 0003)
tools/Csd.ContractGen/        generates packages/contract from Csd.Core.Contracts (ADR 0007)
tests/Csd.Core.Tests/         unit and golden tests per module
tests/Csd.ArchitectureTests/  module dependency rules (NetArchTest)
tests/fixtures/               shared fixtures (diagram-contract 10)
package.json                  npm workspaces root
packages/contract/            TypeScript contract types, generated from Csd.Core.Contracts
packages/canvas/              the canvas (webview code) + dev harness
packages/vscode/              the VS Code extension (host)
docs/                         specs, decisions, plan, tasks
examples/                     sample .cs / .csd files
```

## Engine modules (`Csd.Core`)

`Csd.Core` is a modular monolith in **one project**; modules are namespaces ([ADR 0002](adr/0002-modular-monolith-single-core-project.md)).

| Module | Namespace | Responsibility | Spec |
|---|---|---|---|
| Contracts | `Csd.Core.Contracts` | Records of the component contract (diagram model, canvas edits, text edits, diagnostics, metrics, settings). Source for the generated TypeScript types. Shared kernel. | diagram-contract 3–7 |
| Model | `Csd.Core.Model` | Parse `.csd` text with Roslyn into the model: types, members, diagram attributes, file-level settings, diagnostics. | csd-syntax 2–4 |
| Diagram | `Csd.Core.Diagram` | Derive edges, apply visibility and dependency settings, measure text, place boxes (auto-layout), route edges. Produces the `DiagramModel`. | csd-syntax 3.6–3.7, 4.5–4.7, 5 |
| Editing | `Csd.Core.Editing` | Turn a canvas edit into minimal text edits; write routes in canonical form; add `using Csd;` and qualified names where needed. | csd-syntax 4.1, 4.7; diagram-contract 5 |
| Conversion | `Csd.Core.Conversion` | C# → `.csd`: create from files/folders, add types, update from code. | csd-syntax 6.1–6.2 |
| Export | `Csd.Core.Export` | Render a `DiagramModel` as SVG. | app-decisions *Export* |
| Service | `Csd.Core.Service` | Facade over the modules: one entry point per engine request (`Render`, `Edit`, `Export`, `Create`, `AddTypes`, `Update`). | diagram-contract 6.2 |

### Dependency rules

Each module may use only the modules listed. Enforced by `tests/Csd.ArchitectureTests`.

| Module | May depend on |
|---|---|
| Contracts | — |
| Model | Contracts |
| Diagram | Contracts, Model |
| Editing | Contracts, Model, Diagram |
| Conversion | Contracts, Model |
| Export | Contracts |
| Service | all modules |
| `Csd.Engine` (project) | Service, Contracts |
| `Csd.ContractGen` (tool, added in phase 02) | Contracts |

Further rules:

- A module's public contract is the public types in its root namespace. Implementation details live in `<Module>.Internal` and are `internal`; no other module may use another module's `Internal` namespace.
- `Csd.Core` has no dependency on the transport (`StreamJsonRpc`) or on `Csd.Engine`.
- External libraries in `Csd.Core`: Roslyn (`Microsoft.CodeAnalysis.CSharp`) for Model, Editing and Conversion. MSAGL (`AutomaticGraphLayout`) for the layered auto-arrange (T-0110), only in `Csd.Core.Diagram.Internal` ([ADR 0010](adr/0010-msagl-for-auto-arrange.md)); checked by an architecture test, and no MSAGL type is public.
- A new dependency between modules needs an ADR and an update of this table and the architecture tests.

## Patterns

Chosen where they remove a concrete problem ([ADR 0009](adr/0009-design-patterns.md)):

| Pattern | Where | Problem it solves |
|---|---|---|
| Facade | `Csd.Core.Service` | The engine process and tests need one stable entry point instead of wiring modules themselves. |
| Command | `Csd.Core.Editing`: one handler per canvas edit kind | 17 edit kinds with different rules plus `batch`; a handler per kind keeps each rule isolated and testable, and `batch` composes them. |
| Strategy | `Csd.Core.Diagram`: `IEdgeRouter`, `IAutoLayout` | Routing and layout algorithms are tuned or replaced (spike T-0003, ADR 0010) without touching edge derivation. |
| Visitor | `Csd.Core.Model`: Roslyn `CSharpSyntaxWalker` subclasses | Walking the syntax tree for types, members and attributes without type switches spread over the code. |
| Adapter (after v1) | `Csd.Core.Diagram.Internal`: MSAGL layered layout behind `IAutoLayout` ([ADR 0010](adr/0010-msagl-for-auto-arrange.md)) | MSAGL's geometry graph (y-up, sources above targets) must not leak into the module; the adapter converts and can be replaced by our own layout. |

## TypeScript side

npm workspaces, esbuild, Vitest ([ADR 0006](adr/0006-typescript-workspaces-esbuild-vitest.md)).

| Package | Responsibility | May depend on |
|---|---|---|
| `@csd/contract` | Contract types, generated from `Csd.Core.Contracts` ([ADR 0007](adr/0007-contract-types-generated-from-csharp.md)) | — |
| `@csd/canvas` | Render the diagram model as SVG; gestures → canvas edits; provisional feedback while dragging | `@csd/contract` |
| `csd-vscode` | Custom editor, engine process, commands, `csd` language, diagnostics | `@csd/contract`; loads the canvas bundle into its webview |

The canvas must not import anything from VS Code; it talks only through the messages in diagram-contract 7. That keeps it reusable in Visual Studio.

## Code view

A `csd` language whose TextMate grammar embeds the built-in C# grammar; engine diagnostics are shown in the Problems panel. A language server comes later ([ADR 0008](adr/0008-code-view-csd-language.md)).

## Cross-cutting

- **Logging:** the engine logs to stderr (Microsoft.Extensions.Logging, console provider to stderr); the host forwards it to an output channel.
- **Errors:** JSON-RPC errors as in diagram-contract 9.2.
- **Settings:** VS Code settings `csd.*` are passed to the engine per request (diagram-contract 6.2).
- **Versioning:** protocol and format versions in `Csd.Core.Contracts.ProtocolVersion` / `FormatVersion`.

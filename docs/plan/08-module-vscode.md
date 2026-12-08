# Phase 08 — Module: VS Code extension

> Code: `packages/vscode` · Status: **done** · Signed off by the user on 2026-12-07 after hand testing (contract and tasks approved by the user 2026-12-07; all tasks done 2026-12-07, see [day report](../reports/2026-12-07-day.md)).

## Goal

Host the diagram editor in VS Code: own the document, run the engine, bridge canvas and engine, provide the code view and commands.

## Entry criteria

- Phase 01 signed off; dependencies done: `@csd/contract`, the canvas bundle, the engine process.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** custom text editor `csd.diagram` (default for `*.csd`) with the canvas webview (CSP, resource URIs); runtime acquisition via the .NET Install Tool and engine process lifecycle (start, restart on crash, stop); flows 2.1–2.3 of diagram-contract (debounced render, version check, one undo step per edit); *Open as Code* / *Reveal*; `csd` language and grammar (ADR 0008) with diagnostics in Problems; settings `csd.*` (mapped to the `diagram/edit` settings: `csd.routes.jogThreshold` → `jogThreshold`, defaulting to the grid size when a grid is set and the setting is not changed; `csd.routes.minStub` → `minStub`); output channel for engine logs; diagnostics for `.csd` text documents also when no diagram is open (the host calls `diagram/render` for open `csd` documents and publishes only the diagnostics, ADR 0008).
- **Out:** the conversion commands (phase 09) and the *Export as SVG* command (phase 10), engine and VS Code side; the placeholders in `package.json` stay until then.

**Depends on:** `@csd/contract`, the canvas bundle, the engine process.

**Owned data:** Per open diagram: the webview, the last model's document version.

**Key interfaces (names, detailed at phase start):** `activate`, `DiagramEditorProvider`, `EngineClient`, `RuntimeLocator`, `DiagnosticsPublisher`.

**Rough scope:** Medium. Includes a follow-up spike: find a way to make drops from the VS Code Explorer reach the diagram webview (T-0005 found none on 1.149/Windows; try other versions/platforms, proposed APIs, OS Shift-drop with file contents). Engine start per spike T-0006: `RuntimeLocator` = `dotnet.findPath`, then `dotnet.acquire` with progress (first download about 9 s; `undefined` = failure, Install Tool shows its own error, we add one *Retry* message); dispose the connection on process exit; engine publish output (13 MB, no `.pdb`) in `packages/vscode/engine/`. Also fix: a `.csd` opened from the command line opens as text, not in the default custom editor (seen in T-0005/T-0007).

**Acceptance criteria (high level)**

- Opening `AbstractFactory.csd` shows the diagram; dragging a box changes `Position` in the text; undo restores it.
- Reopening as text shows C# colouring and engine diagnostics, no C# extension errors.
- Killing the engine process recovers on the next request.
- A few `@vscode/test-electron` integration tests cover open, edit, undo.
- Before the release candidate, open, edit and engine start are checked by hand on at least one platform other than Windows (macOS or Linux).

## Contract

Written 2026-12-07 at the start of the phase. Package `csd-vscode` (`packages/vscode`). Decisions D-53..D-60 below; D-61..D-67 were taken during the tasks.

**Layering (D-53).** As in the canvas (D-46), the logic lives in modules that do **not** import `vscode`, so Vitest tests them with fakes or the real engine process. Only thin adapters touch the VS Code API.

```
src/
  extension.ts          activate / deactivate: composition root (vscode)
  runtime.ts            RuntimeLocator (vscode: .NET Install Tool commands)
  engineClient.ts       EngineClient (node only: child process + vscode-jsonrpc)
  diagramSession.ts     DiagramSession (pure: flows 2.1–2.3)
  settings.ts           readEditSettings (pure mapping) + a small vscode reader
  reveal.ts             elementAt (pure: cursor → element id)
  diagramEditor.ts      DiagramEditorProvider (vscode: custom editor, webview, commands)
  diagnostics.ts        DiagnosticsPublisher (vscode: Problems panel)
webview/main.ts         webview entry: createCanvas from @csd/canvas, wired to acquireVsCodeApi()
engine/                 published Csd.Engine (Release, no .pdb), built by `npm run build:engine`
```

### Public types

```ts
// runtime.ts — spike T-0006
interface RuntimeLocator {
  /** dotnet.findPath (≥ 10.0, no previews), else dotnet.acquire with progress. undefined = no runtime (the Install Tool
   *  has shown its error; we show one "CSD needs the .NET 10 runtime" message with Retry). Cached after success. */
  locate(): Promise<string | undefined>;      // never waits on the message: undefined at once
  onRetry(listener: () => void): void;         // Retry picked → sessions render again
}

// engineClient.ts — one engine process for the whole extension (ADR 0004: stateless, shared by all documents)
interface EngineClientOptions {
  dotnet: () => Promise<string | undefined>;   // RuntimeLocator.locate
  engineDll: string;                           // <extension>/engine/Csd.Engine.dll
  log: (line: string) => void;                 // engine stderr + client events → output channel "CSD"
}
// also: reset() clears the exit history (Restart Engine, D-55); processId for diagnostics
class EngineClient {
  render(params: RenderParams, token?: CancellationToken): Promise<RenderResult>;   // the session cancels obsolete renders
  edit(params: EditParams, token?: CancellationToken): Promise<EditResult>;
  dispose(): Promise<void>;                    // shutdown + exit, kill after 2 s
}
class EngineUnavailableError extends Error {}  // no runtime, or restarts exhausted (D-55)
// Engine errors surface as ResponseError with ErrorCodes (diagram-contract 9.2).

// diagramSession.ts — Mediator between one canvas and the engine for one document (flows 2.1–2.3)
interface SessionDocument {
  uri: string;
  version(): number;
  text(): string;
  applyEdits(edits: TextEdit[]): Promise<boolean>;   // one WorkspaceEdit = one undo step
}
interface SessionPorts {
  document: SessionDocument;
  engine: Pick<EngineClient, "render" | "edit">;
  post(message: HostMessage): void;
  settings(): EditSettings;
  openAsCode(range?: Range): void;
  export(format: "svg"): void;                       // phase 10; until then an information message
}
class DiagramSession {
  constructor(ports: SessionPorts);
  receive(message: CanvasMessage): Promise<void>;    // ready, metricsChanged, edit, openAsCode, export
  documentChanged(): void;                           // debounced render (150 ms, D-59)
  select(ids: string[]): void;                       // Reveal in Diagram
  theme(kind: ThemeKind): void;
  readonly model: DiagramModel | undefined;          // last good model (for Reveal)
  dispose(): void;
}

// settings.ts
function readEditSettings(get: (key: string) => unknown, changed: (key: string) => boolean): EditSettings;
// csd.typeLevelEdgeForm → typeLevelEdgeForm; csd.routes.minStub → minStub; csd.grid > 0 → grid;
// csd.routes.jogThreshold → jogThreshold, defaulting to the grid size when a grid is set and the setting is unchanged.

// reveal.ts
function elementAt(model: DiagramModel, position: Position): string | undefined;   // innermost box / member line by source range

// diagramEditor.ts
class DiagramEditorProvider implements vscode.CustomTextEditorProvider { /* one DiagramSession per panel */ }
// diagnostics.ts
class DiagnosticsPublisher implements vscode.Disposable { /* every open `csd` document, debounced render → Problems */ }
```

### Messages and flows

- **Consumed from the canvas (7.2):** `ready` (store metrics, render, send `model`), `metricsChanged` (re-render), `edit` (2.3), `openAsCode` (reopen with the text editor, at the range), `export` (phase 10).
- **Sent to the canvas (7.1):** `model`, `editRejected`, `select`, `theme`.
- **Edit (2.3):** stale version → `editRejected stale` + current `model`. Engine `invalidEdit` / `unreadableText` → `editRejected invalid` with the message. Edits applied as one `WorkspaceEdit` (one undo step); the document change triggers the render. **No edits → re-send the current model at once (P-03, step 7).**
- **Render:** an older result than the latest request is dropped (only the newest document version is sent).

### Owned data

Per open diagram: the webview panel, its `DiagramSession` (metrics, last model and its document version). Per extension: one `EngineClient`, the runtime path, the output channel, the diagnostics collection.

### Error handling

| Situation | Behaviour |
|---|---|
| No .NET runtime | Each diagram shows an error state (status line in the canvas) with the message; *Retry* in the notification restarts the lookup. |
| Engine process exits | Connection disposed; the next request starts a new process (D-55). |
| Text unreadable | `model` without `model` → canvas greys the last model (7.1). |
| Edit rejected by the engine | `editRejected invalid` with the engine's message. |
| Unexpected host error | Logged to the output channel; the canvas gets `editRejected invalid` (for edits) or keeps its model. |

### Patterns

- **Mediator** (`DiagramSession`): canvas and engine never talk directly; one place owns version checks and the edit flow.
- **Adapter** (`SessionDocument`, `EngineClient`): VS Code's `TextDocument` and the JSON-RPC process behind small interfaces, so the session is testable.
- **Facade** (`EngineClient`): process start, runtime lookup, restart and JSON-RPC behind `render` / `edit`.

### Decisions

| Id | Decision | Affects |
|---|---|---|
| D-53 | Host logic (session, engine client, settings mapping, reveal lookup) does not import `vscode`; Vitest tests it with fakes and the real engine. Thin adapters touch the API. | VS Code |
| D-54 | `DiagnosticsPublisher` renders every open `csd` text document itself (debounced), independent of open diagrams; a second render while a diagram is open is accepted (warm render ≈ 10 ms). | VS Code |
| D-55 | Engine restart: after an exit, the next request starts a new process. More than 3 exits within 60 s → `EngineUnavailableError` and an error message with *Restart Engine*. | VS Code |
| D-56 | New command `csd.revealInDiagram` (editor context menu of `csd` documents): opens the diagram and selects the innermost element at the cursor. | VS Code |
| D-57 | The webview loads one bundle `dist/webview.js` (esbuild, browser, from `@csd/canvas`). CSP: `default-src 'none'`, scripts by nonce, `style-src ${cspSource} 'unsafe-inline'` (the canvas injects its stylesheet and positions menus with inline styles), `font-src ${cspSource}`. | VS Code |
| D-58 | `retainContextWhenHidden: true`, so switching tabs keeps zoom, pan and selection. | VS Code |
| D-59 | Renders after a text change are debounced by 150 ms (diagram-contract 2.2); the first render and the P-03 re-send are immediate. | VS Code |
| D-60 | The engine is published into `packages/vscode/engine/` by `npm run build:engine` (`dotnet publish -c Release`); `npm run build` of the extension does not run it, tests do when the folder is missing. | VS Code |
| D-61 | Menus and *Reveal in Diagram* pick `.csd` files by `resourceExtname`, not `editorLangId` (users may map `*.csd` to `csharp`). | VS Code |
| D-62 | `@csd/canvas` exports `src/index.ts` (`main` / `types`), like `@csd/contract`. | Canvas |
| D-63 | `EngineUnavailableError.reason` (`runtime` / `restarts` / `stopped`); only `restarts` offers *Restart Engine*, one message at a time. A failed runtime lookup is remembered until *Retry* or *Restart Engine*. | VS Code |
| D-64 | Drag + undo, theme and Go to Code are checked by the integration tests (T-0047), not by hand. | VS Code |
| D-65 | Activation also on `workspaceContains:**/*.csd`. | VS Code |
| D-66 | `activate` returns a test API only in test mode (sessions, messages sent to the canvas, engine pid). | VS Code |
| D-67 | The integration tests run in CI: own Linux job with `xvfb-run`. | VS Code |
| D-84 | The extension runs fully in untrusted folders (Restricted Mode), `capabilities.untrustedWorkspaces.supported: true`: the engine only parses text, never builds or runs code, and its working directory is its own folder; CSD's settings are layout values only. The `dotnet` path comes from the .NET Install Tool, which restricts its own path settings (`existingDotnetPath`, …) in Restricted Mode (checked with 3.2.0; older versions not checked). A future setting that names a path or program must be listed in `restrictedConfigurations`. Added 2026-12-08 after the v0.1.0 test (T-0058). | VS Code |

## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0042](../tasks/T-0042-engine-client.md) | Engine publish, `RuntimeLocator`, `EngineClient` (start, restart, logs) | — |
| [T-0043](../tasks/T-0043-diagram-session.md) | `DiagramSession` (flows 2.1–2.3, P-03), settings mapping, `elementAt` | — |
| [T-0044](../tasks/T-0044-diagram-editor.md) | `DiagramEditorProvider`, webview bundle and CSP, theme, *Open as Code*, *Reveal in Diagram* | T-0042, T-0043 |
| [T-0045](../tasks/T-0045-diagnostics.md) | `DiagnosticsPublisher` (Problems for `csd` documents) | T-0042 |
| [T-0046](../tasks/T-0046-open-from-command-line.md) | A `.csd` opened from the command line or at startup opens as a diagram | T-0044 |
| [T-0047](../tasks/T-0047-extension-integration-tests.md) | `@vscode/test-electron` tests: open, edit, undo, engine restart | T-0044, T-0045 |
| [T-0048](../tasks/T-0048-spike-explorer-drop.md) | Spike (timeboxed): drops from the Explorer into the diagram webview | — |

T-0042 and T-0043 touch separate files and may run in parallel.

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

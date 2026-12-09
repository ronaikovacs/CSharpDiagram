# Phase 02 — Module: Contracts

> Code: `Csd.Core.Contracts` + `packages/contract` · Status: **done** · Signed off by the user on 2026-12-06 (M1 reached: contract types on both sides).

## Goal

Define the component contract as C# records and generate the TypeScript types from them, so engine, canvas and host share one definition.

## Entry criteria

- Phase 01 signed off; dependencies done: none (shared kernel).
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** records for everything in [diagram-contract.md](../diagram-contract.md) 3–7 (geometry, ids as strings, `DiagramModel`, `CanvasEdit` union, `TextEdit`, `Diagnostic`, `TextMetrics`, request/result types, host↔canvas messages); JSON serialization options (camelCase, string enums, discriminator `kind` / `type`); the TypeScript generator and its build step.
- **Out:** any logic. Element-id construction lives in Model/Diagram.

**Depends on:** none (shared kernel).

**Owned data:** The contract records only; no state.

**Key interfaces (names, detailed at phase start):** `ProtocolVersion`, `FormatVersion`, `DiagramModel`, `Box`, `Edge`, `Note`, `CanvasEdit` (+ one record per kind), `TextEdit`, `Diagnostic`, `TextMetrics`, `RenderParams` / `RenderResult`, `EditParams` / `EditResult`, `ContractJson` (serializer options).

**Rough scope:** About 40 small records following the record conventions from spike T-0004 (trailing `= null` optionals, `[JsonPolymorphic]` unions named as in TypeScript, enums for string-literal unions). Also: `ContractJson.Options`; the reflection generator `tools/Csd.ContractGen` with `npm run generate:contract`; the drift test; round-trip tests. Adding `tools/Csd.ContractGen` to the architecture tests (Contracts only).

**Acceptance criteria (high level)**

- Every type in diagram-contract.md 3–7 exists in C# and in `@csd/contract`.
- C# serialization of a sample of each type matches the JSON shape in the contract (camelCase, omitted optionals, string enums).
- Regenerating the TypeScript types produces no diff; CI fails on drift.
- Theme colours for the canvas (ADR 0005, contract 7.1) are decided and added, or explicitly postponed. (The conversion requests, incl. adding types, are added in phase 09.)

## Contract

Written 2026-12-05 at the start of the phase. The types below are the public contract of namespace `Csd.Core.Contracts`; `@csd/contract` exports the same names, generated. The JSON shapes are those of [diagram-contract.md](../diagram-contract.md). The module holds data only: no logic besides constants and default values.

### Record conventions (ADR 0007, spike T-0004)

- Sealed positional records. Optional values are trailing `T? X = null` parameters; they are omitted from JSON when null. Lists are `IReadOnlyList<T>` (never null; empty lists are written as `[]`).
- Unions: an abstract record with `[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind" | "type")]` and one `[JsonDerivedType]` per case. The C# name is the TypeScript name.
- String-literal unions become enums, serialized as camelCase strings. `"file" | string` stays `string`.
- Numbers: `int` for text positions, versions, counts and `Draw` lengths; `double` for geometry and metrics.
- XML doc comments on every public type and parameter; the generator copies them to JSDoc.
- Type names follow the spec, including `Range` and `Position` (user decision, 2026-12-05). C# files outside `Csd.Core.Contracts` that use them add `using Range = Csd.Core.Contracts.Range;` because `System.Range` is always imported; the canvas imports them with an alias where the DOM `Range` is in scope.

### Types by spec section

| Spec | C# types | Notes |
|---|---|---|
| 3.1 | `Point`, `Rect`, `Side` (enum), `Position`, `Range`, `TextEdit` | |
| 4 | `DiagramModel`, `CanvasSize` (`canvas`) | |
| 4.1 | `Box`, `BoxHeader` (`header`), `TypeKind` (enum), `Compartment`, `CompartmentKind` (enum), `MemberLine` | |
| 4.2 | `Edge`, `EdgeKind` (enum), `Anchor`, `EdgeLabel`, `LabelRole` (enum), `TextAnchor` (enum: `start`, `middle`, `end`), `Qualifier` (`qualifier`) | `route` is `IReadOnlyList<int>?` |
| 4.3 | `Note`, `HiddenElement` | `owner` is `string` |
| 5.1 | `CanvasEdit` (abstract, discriminator `kind`) with 18 cases: `MoveBoxEdit`, `ResizeBoxEdit`, `ResetSizeEdit`, `SetCollapsedEdit`, `SetColorEdit`, `RerouteEdgeEdit`, `ResetRouteEdit`, `SetAnchorEdit`, `ResetAnchorEdit`, `MoveLabelEdit`, `SetEdgeKindEdit`, `AddNoteEdit`, `MoveNoteEdit`, `SetNoteTextEdit`, `DeleteNoteEdit`, `HideEdit`, `ShowEdit`, `BatchEdit` (phase 11 adds `SetTitleEdit`, `SetMemberStyleEdit`, `SetDependenciesEdit`, `SetScopeEdit`, `RenameMemberEdit`, `SetMultiplicityEdit`, `SetAccessEdit`, `SetTypeKindEdit` and the enum `Multiplicity`); enums `AnchorEnd` (`from`, `to`) and `MemberEdgeKind` (`association`, `aggregation`, `composition`, `none`) | `SetColorEdit.Color` is optional (absent removes the colour) |
| 6.2 | `InitializeParams`, `InitializeResult`, `RenderParams`, `RenderResult`, `EditParams`, `EditSettings` (`settings`), `TypeLevelEdgeForm` (enum), `EditResult`, `ExportParams`, `ExportFormat` (enum, `svg` only), `ExportResult` | `ExportParams` / `ExportResult` are defined here; phase 10 adds the method |
| 6.2 (conversion) | `SourceFile`, `CreateParams`, `CreateResult`, `ConvertParams`, `ConvertResult` | Added in phase 09 (T-0049) |
| 6.3 | `Diagnostic`, `DiagnosticSeverity` (enum) | |
| 7.1 | `HostMessage` (abstract, discriminator `type`): `ModelMessage`, `EditRejectedMessage`, `SelectMessage`, `ThemeMessage`; enums `RejectReason`, `ThemeKind` (`light`, `dark`, `highContrast`) | |
| 7.2 | `CanvasMessage` (abstract, discriminator `type`): `ReadyMessage`, `MetricsChangedMessage`, `EditMessage`, `OpenAsCodeMessage`, `ExportMessage` | |
| 8 | `TextMetrics` with `TextMetrics.Default` | Defaults: font `Consolas, 'Cascadia Mono', monospace`, size 11, `charWidth` 6.05, line height 16, padding 8. `Default` is C# only (the generator writes no static members of records); the canvas measures its own metrics |
| 9.1 | `ProtocolVersion.Current`, `FormatVersion.Current` / `Supported` (exist) | |
| 9.2 | `ErrorCodes` (static class): `UnsupportedProtocol` −32010, `UnreadableText` −32011, `InvalidEdit` −32012 (renumbered 2026-12-07, P-02), `RequestCancelled` −32800 | |
| — | `ContractJson.Options` | The serializer options of ADR 0007 |

Not in this phase: the conversion requests (phase 09 adds them).

### Generated TypeScript

- `tools/Csd.ContractGen` (console app, uses only `Csd.Core.Contracts`) writes `packages/contract/src/generated.ts`; `npm run generate:contract` runs it. `index.ts` re-exports it and contains nothing else.
- Mapping as in ADR 0007. In addition, static classes with public constants become `export const ProtocolVersion = { current: "0.1" } as const;` (also `FormatVersion`, `ErrorCodes`), so the host has the error codes and versions too. `FormatVersion.Supported` becomes `supported: ["0.1"]`.
- Unions are exported both as the union type (`CanvasEdit`) and as one interface per case (`MoveBoxEdit`).

### Errors and unknown data

- Reading JSON with `ContractJson.Options` throws `JsonException` for an unknown `kind` / `type`, an unknown property, a missing required property, `null` for a non-nullable property, a property name in another case, a number in a string, or an integer enum value. A union object without a `kind` / `type` spelled exactly (missing, or e.g. `"Kind"`), also nested in a `batch`, throws `NotSupportedException` instead (System.Text.Json cannot create the abstract base; found in T-0013). Phase 06 maps both exceptions to `invalidEdit` (for edits) or JSON-RPC invalid params.
- Lenient on purpose: the discriminator may appear anywhere in the object (`AllowOutOfOrderMetadataProperties`), and enum names are matched case-insensitively (System.Text.Json). Both are written in diagram-contract 3 and 9.1.
- Diagram-contract 9.1 is changed accordingly (user decision, 2026-12-05): the engine is strict; host and canvas ignore unknown properties and unknown `type` / `kind` values.

### Theme colours

Not part of the contract (user decision, 2026-12-05). The canvas styles itself with VS Code's CSS variables (`--vscode-editor-foreground`, …) and the `theme` message tells it the theme kind. SVG export (phase 10) picks its own colours. Diagram-contract 7.1 says so.

### Patterns

None. Unions use System.Text.Json polymorphism; the generator is a plain function over reflection data.

## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0011](../tasks/T-0011-contract-generator.md) | Serializer options, common types and the TypeScript generator | — |
| [T-0012](../tasks/T-0012-diagram-model-records.md) | Diagram model records and the fixture round trip | T-0011 |
| [T-0013](../tasks/T-0013-canvas-edit-records.md) | Canvas edit union | T-0011 |
| [T-0014](../tasks/T-0014-protocol-and-message-records.md) | JSON-RPC, message, metrics and error types | T-0012, T-0013 |

T-0012 and T-0013 touch separate files but both regenerate `generated.ts`, so they run one after the other.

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
- User sign-off: given 2026-12-06.

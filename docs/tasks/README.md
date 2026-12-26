# Tasks and bugs

One file per task or bug: `T-NNNN-short-title.md` (task, spike, chore, review) or `B-NNNN-short-title.md` (bug). Front matter:

```yaml
id: T-0001            # unique, consecutive
type: task            # task | spike | chore | review | bug
phase: 01-planning    # phase doc name in ../plan/
module: none          # contracts | model | diagram | editing | engine-host | canvas | vscode | visualstudio | conversion | export | none
status: todo          # todo | doing | review | done
priority: high        # high | medium | low
depends-on: []        # ids
```

Body: *Description*, *Acceptance criteria* (checkboxes), *Notes*, *Result*. The structure maps to GitHub issues later (milestone = phase, issue = task).

Picking up a task: take the first `todo` task of the current phase whose dependencies are `done`, set it to `doing`, work on a branch `<type>/<id>-<slug>` (e.g. `spike/T-0002-roslyn-minimal-edits`), and set it to `review` when the acceptance criteria are met.

## Phase 01 — Planning

| Task | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0001](T-0001-create-github-repo.md) | chore | Create the GitHub repository and push | done | high | — |
| [T-0002](T-0002-spike-roslyn-minimal-edits.md) | spike | Minimal attribute rewriting with Roslyn | done | high | — |
| [T-0003](T-0003-spike-orthogonal-router.md) | spike | Orthogonal router and auto-layout approach | done | high | — |
| [T-0004](T-0004-spike-contract-type-generation.md) | spike | Generate TypeScript types from C# contract records | done | high | — |
| [T-0005](T-0005-spike-webview-explorer-drop.md) | spike | Drop from the Explorer into a custom-editor webview | done | medium | T-0007 |
| [T-0006](T-0006-spike-engine-startup.md) | spike | Runtime acquisition, engine start and JSON-RPC round trip | done | high | T-0007 |
| [T-0007](T-0007-node-toolchain.md) | chore | Install Node.js and verify the TypeScript scaffold | done | high | — |
| [T-0008](T-0008-first-fixture.md) | task | First fixture: AbstractFactory | done | high | — |
| [T-0010](T-0010-verify-scaffold.md) | chore | Verify the scaffold on a clean clone | done | high | — |
| [T-0009](T-0009-planning-review.md) | review | Planning review and sign-off | done | high | T-0002 … T-0008, T-0010 |

## Phase 02 — Module: Contracts (done, signed off 2026-12-06)

| Task | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0011](T-0011-contract-generator.md) | task | Serializer options, common types and the TypeScript generator | done | high | — |
| [T-0012](T-0012-diagram-model-records.md) | task | Diagram model records and the fixture round trip | done | high | T-0011 |
| [T-0013](T-0013-canvas-edit-records.md) | task | Canvas edit union | done | high | T-0011 |
| [T-0014](T-0014-protocol-and-message-records.md) | task | JSON-RPC, message, metrics and error types | done | high | T-0012, T-0013 |

## Phase 03 — Module: Model (done, signed off 2026-12-07)

| Task | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0015](T-0015-parser-and-types.md) | task | Parser, syntax diagnostics, types, usings and ids | done | high | — |
| [T-0016](T-0016-members.md) | task | Members, type references, records and delegates | done | high | T-0015 |
| [T-0017](T-0017-diagram-attributes.md) | task | Diagram attributes: recognition, arguments, placement, file settings | done | high | T-0016 |
| [T-0018](T-0018-model-diagnostics-and-golden-tests.md) | task | Remaining Model diagnostics and golden tests on the spec examples | done | high | T-0017 |

## Phase 04 — Module: Diagram (done, signed off 2026-12-07)

| Task | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0019](T-0019-resolution-and-visibility.md) | task | Diagram contract types, type resolution and visibility | done | high | — |
| [T-0020](T-0020-edge-derivation.md) | task | Edge derivation | done | high | T-0019 |
| [T-0021](T-0021-boxes-and-members.md) | task | Boxes, headers, member lines and text measurement | done | high | T-0020 |
| [T-0022](T-0022-layout-and-notes.md) | task | Auto-placement and notes | done | medium | T-0021 |
| [T-0023](T-0023-edge-routing.md) | task | Anchors and orthogonal edge routing | done | high | T-0022 |
| [T-0024](T-0024-labels-and-golden.md) | task | Labels, qualifiers, bounds and the fixture golden test | done | high | T-0023 |

## Phase 05 — Module: Editing (done, signed off 2026-12-07)

| Task | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0025](T-0025-editing-core-and-box-edits.md) | task | Edit applier, context, attribute writer, text diff, box edits | done | high | — |
| [T-0026](T-0026-note-and-visibility-edits.md) | task | Note edits, hide and show | done | high | T-0025 |
| [T-0027](T-0027-edge-attribute-edits.md) | task | Anchors, labels, edge kinds, reset route; type-level forms | done | high | T-0025 |
| [T-0028](T-0028-route-canonicalizer.md) | task | Route canonical form and `rerouteEdge` | done | high | T-0027 |
| [T-0029](T-0029-batch-golden-roundtrip.md) | task | `batch`, golden edit fixtures, round trip through Diagram | done | high | T-0026, T-0028 |

## Phase 06 — Engine host (done, signed off 2026-12-07)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0030](T-0030-service-facade.md) | task | `CsdService` facade and `ServiceException` | done | high | — |
| [T-0031](T-0031-engine-jsonrpc-server.md) | task | `Csd.Engine` JSON-RPC server, logging, publish settings | done | high | T-0030 |
| [T-0032](T-0032-engine-integration-tests.md) | task | Integration tests: process, initialize/render/edit, errors, cancellation | done | high | T-0031 |

## Phase 07 — Canvas (done, signed off 2026-12-07)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0033](T-0033-canvas-renderer.md) | task | `SvgNode`, renderer, styles | done | high | — |
| [T-0034](T-0034-canvas-shell.md) | task | Viewport, selection, metrics, message bridge, `createCanvas`, dev harness | done | high | T-0033 |
| [T-0035](T-0035-canvas-gestures.md) | task | Gesture controller: boxes, notes, anchors, labels; provisional feedback | done | high | T-0034 |
| [T-0036](T-0036-canvas-route-editing.md) | task | Route editing gestures | done | high | T-0035 |
| [T-0037](T-0037-canvas-commands.md) | task | Context menus and commands | done | high | T-0034 |
| [T-0038](T-0038-generic-method-ids.md) | task | Generic arity in method ids; explicit interface names in boxes (D-14 change) | done | medium | — |
| [T-0039](T-0039-canvas-theme-note-drag.md) | bug | High-contrast theme; note-drag connector end | done | high | — |
| [T-0040](T-0040-note-line-box-drag.md) | bug | Note line follows a dragged class | done | high | — |
| [T-0041](T-0041-signoff-and-parked.md) | chore | Sign-off 03–07; P-01 golden fixture, P-02 error codes, P-03 no-op rule | done | high | — |

## Phase 08 — VS Code extension (done, signed off 2026-12-07)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0042](T-0042-engine-client.md) | task | Engine publish, `RuntimeLocator`, `EngineClient` | done | high | — |
| [T-0043](T-0043-diagram-session.md) | task | `DiagramSession`, settings mapping, `elementAt` | done | high | — |
| [T-0044](T-0044-diagram-editor.md) | task | `DiagramEditorProvider`, webview, commands | done | high | T-0042, T-0043 |
| [T-0045](T-0045-diagnostics.md) | task | `DiagnosticsPublisher` | done | medium | T-0042 |
| [T-0046](T-0046-open-from-command-line.md) | bug | A `.csd` opened from the command line opens as a diagram | done | medium | T-0044 |
| [T-0047](T-0047-extension-integration-tests.md) | task | `@vscode/test-electron` integration tests | done | high | T-0044, T-0045 |
| [T-0048](T-0048-spike-explorer-drop.md) | spike | Spike: drops from the Explorer into the diagram webview | done | low | — |

## Phase 09 — Conversion (done, signed off 2026-12-08)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0049](T-0049-conversion-contract.md) | task | Contract records, diagram-contract 6.2, generated TypeScript | done | high | — |
| [T-0050](T-0050-create-csd.md) | task | `CsdGenerator`: create a `.csd` from code (6.1) | done | high | T-0049 |
| [T-0051](T-0051-update-and-add.md) | task | `CsdUpdater`: add types and update from code (6.2) | done | high | T-0050 |
| [T-0052](T-0052-conversion-engine.md) | task | Service methods and engine requests | done | high | T-0051 |
| [T-0053](T-0053-conversion-commands.md) | task | VS Code commands: Create .csd, Add to Diagram, Update from Code | done | high | T-0052 |

## Phase 10 — Export (done, signed off 2026-12-08)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0054](T-0054-svg-exporter.md) | task | `SvgExporter` with golden test | done | high | — |
| [T-0055](T-0055-export-engine.md) | task | `CsdService.Export` and `diagram/export` | done | high | T-0054 |
| [T-0056](T-0056-export-command.md) | task | VS Code: *Export as SVG* | done | high | T-0055 |

## Phase 11 — Editing settings from the diagram (done, signed off 2026-12-10)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0069](T-0069-authoring-spec-and-contract.md) | task | Spec and contract for the new edits and model fields | done | high | — |
| [T-0070](T-0070-file-settings-edits.md) | task | Engine: file settings edits | done | high | T-0069 |
| [T-0071](T-0071-diagram-settings-popup.md) | task | Canvas: Diagram Settings popup | done | high | T-0069 |
| [T-0072](T-0072-set-visibility-edit.md) | task | Engine: setAccess | done | medium | T-0069 |
| [T-0073](T-0073-visibility-menus.md) | task | Canvas: Accessibility submenus | done | medium | T-0069 |
| [T-0074](T-0074-set-type-kind-edit.md) | task | Engine: setTypeKind | done | medium | T-0069 |
| [T-0075](T-0075-kind-menu.md) | task | Canvas: Kind submenu | done | medium | T-0069 |
| [T-0076](T-0076-rename-and-multiplicity-edits.md) | task | Engine: renameMember and setMultiplicity | done | high | T-0069 |
| [T-0077](T-0077-member-line-popup.md) | task | Canvas: member line popup | done | high | T-0069 |
| [T-0078](T-0078-structural-lines-follow-types.md) | task | Diagram: nesting and inheritance lines follow their types | done | medium | T-0069 |
| [T-0079](T-0079-infinite-canvas-check.md) | chore | Canvas: the canvas feels infinite | done | low | — |
| [T-0081](T-0081-format-0-2-name-and-type.md) | task | Format 0.2: no multiplicity arguments, no Label text | done | medium | T-0069 |
| [T-0080](T-0080-authoring-end-to-end.md) | chore | End-to-end check in VS Code and release | done | medium | T-0070, T-0071, T-0072, T-0073, T-0074, T-0075, T-0076, T-0077, T-0078, T-0079, T-0081 |

## Phase 12 — Adding, editing and deleting members (done, signed off 2026-12-10)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0082](T-0082-member-editing-spec-and-contract.md) | task | Spec and contract for member edits and model fields | done | high | — |
| [T-0083](T-0083-member-specs-in-model.md) | task | Diagram: member specs, member kinds and type names in the model | done | high | T-0082 |
| [T-0084](T-0084-add-member-edit.md) | task | Engine: addMember | done | high | T-0082 |
| [T-0085](T-0085-edit-delete-member-edits.md) | task | Engine: editMember and deleteMember | done | high | T-0082 |
| [T-0086](T-0086-add-base-type-edit.md) | task | Engine: addBaseType | done | medium | T-0082 |
| [T-0087](T-0087-member-form-popup.md) | task | Canvas: member form popup, + buttons, edit and delete entries | done | high | T-0082 |
| [T-0088](T-0088-draw-to-connect.md) | task | Canvas: connector handle and drop menu with line-ending pictures | done | high | T-0082, T-0087 |
| [T-0090](T-0090-one-variable-per-field.md) | task | One variable per field, public interface members | done | high | T-0085 |
| [T-0089](T-0089-members-end-to-end.md) | chore | End-to-end check in VS Code and release | done | medium | T-0083, T-0084, T-0085, T-0086, T-0087, T-0088 |

## Phase 13 — Adding and deleting types (planned 2026-12-10)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0091](T-0091-type-edits-spec-and-contract.md) | task | Spec and contract for `addType`, `deleteType`, `removeBaseType` | done | high | — |
| [T-0092](T-0092-add-type-edit.md) | task | Engine: `addType` | done | high | T-0091 |
| [T-0093](T-0093-delete-type-edits.md) | task | Engine: `deleteType` and `removeBaseType` | done | high | T-0091 |
| [T-0094](T-0094-delete-key.md) | task | Canvas: Delete key on the selection, *Delete Type* and *Remove Base Type* entries | done | high | T-0091 |
| [T-0095](T-0095-type-palette.md) | task | Canvas: palette bar, placing mode and name popup | done | high | T-0091, T-0094 |
| [T-0096](T-0096-types-end-to-end.md) | chore | First look in VS Code (check and release moved to T-0103) | done | medium | T-0092, T-0093, T-0094, T-0095 |
| [T-0097](T-0097-palette-text-buttons.md) | task | Canvas: palette with labelled buttons and + Other | done | high | T-0095 |

## Phase 14 — Renaming types, constructors, association arrows (planned 2026-12-11)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0098](T-0098-rename-constructors-spec.md) | task | Spec and contract: `renameType`, constructor specs, association arrow, multiplicity 1 | done | high | — |
| [T-0099](T-0099-rename-type-edit.md) | task | Engine: `renameType` | done | high | T-0098 |
| [T-0100](T-0100-constructor-specs.md) | task | Engine: constructor specs, `addMember` / `editMember` for constructors | done | high | T-0098, T-0099 |
| [T-0101](T-0101-association-arrow-multiplicity.md) | task | Diagram, export, canvas: association arrow head, multiplicity 1 hidden | done | medium | T-0098 |
| [T-0102](T-0102-rename-and-constructor-ui.md) | task | Canvas: *Rename…* and double-click on the name; *Constructor* in the member form | done | high | T-0098, T-0101 |
| [T-0103](T-0103-phases-13-14-end-to-end.md) | chore | End-to-end check of phases 13 and 14 in VS Code, and release | done | medium | T-0097, T-0099, T-0100, T-0101, T-0102 |

## Phase 15 — Polish and speed (planned 2026-12-12)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0104](T-0104-edit-pipeline-performance.md) | bug | Edits are quadratic in the file size | done | medium | — |
| [T-0105](T-0105-shared-line-parts.md) | task | Draw the shared part of joined lines only once | done | low | — |
| [T-0106](T-0106-hover-shows-plus.md) | task | Hovering a box shows its + icons | done | low | — |
| [T-0107](T-0107-selection-rectangle.md) | task | Selection rectangle; move several boxes at once | done | medium | T-0106 |
| [T-0108](T-0108-phase-15-end-to-end.md) | task | End-to-end check of phase 15 in VS Code, and release 0.4.0 | done | medium | T-0104 … T-0107 |

## Phase 16 — Auto-arrange and pulling in types (started 2026-12-13)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0110](T-0110-arrange-engine.md) | task | Engine: layered auto-arrange (`arrange` edit) | done | high | — |
| [T-0111](T-0111-arrange-ui.md) | task | Canvas and host: *Arrange All* and *Arrange Selection* | done | high | T-0110 |
| [T-0112](T-0112-pull-in-type.md) | task | Pull in a type the diagram only names | done | medium | — |
| [T-0113](T-0113-phase-16-end-to-end.md) | review | End-to-end check of phase 16 in VS Code, and release 0.5.0 | done | medium | T-0110 … T-0112 |

## Phase 17 — Mermaid export and C# skeletons (started 2026-12-13)

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0114](T-0114-mermaid-export-engine.md) | task | Engine: Mermaid `classDiagram` export | done | high | — |
| [T-0115](T-0115-mermaid-export-ui.md) | task | Host and canvas: *Export as Mermaid* | done | high | T-0114 |
| [T-0116](T-0116-skeleton-engine.md) | task | Engine: `.csd` → C# skeleton | done | high | — |
| [T-0117](T-0117-skeleton-ui.md) | task | Host: *Generate C# Skeleton…* | done | high | T-0116 |
| [T-0118](T-0118-phase-17-end-to-end.md) | review | End-to-end check of phase 17 in VS Code, and release 0.6.0 | done | medium | T-0114 … T-0117 |

## Phase 18 — Public release ([plan](../plan/18-public-release.md))

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0119](T-0119-third-party-notices.md) | task | Third-party notices | done | high | — |
| [T-0120](T-0120-marketplace-readme.md) | task | Extension README with screenshots | done | high | — |
| [T-0121](T-0121-icon-and-metadata.md) | task | Icon and Marketplace fields | done | medium | — |
| [T-0122](T-0122-changelog.md) | task | CHANGELOG 0.1.0 → 1.0.0 | done | medium | — |
| [T-0123](T-0123-privacy-check.md) | review | Privacy and security check | done | high | — |
| [T-0124](T-0124-ci-three-systems.md) | task | Extension tests on Windows and macOS | done | medium | — |
| [T-0125](T-0125-publish-workflow.md) | task | Release workflow publishes | done | high | T-0121 |
| [T-0126](T-0126-publisher-and-tokens.md) | chore | Decisions, publisher and tokens | done | high | — |
| [T-0127](T-0127-release-1-0-0.md) | review | Check 1.0.0 and release it | done | high | T-0119, T-0120, T-0121, T-0122, T-0123, T-0124, T-0125, T-0126 |

## Phase 19 — Visual Studio: the diagram editor

| Task | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0128](T-0128-spike-vs-project-and-build.md) | spike | Visual Studio project, contract types and CI build | done | high | — |
| [T-0129](T-0129-spike-vs-diagram-editor.md) | spike | The canvas in a Visual Studio editor window | done | high | T-0128 |
| [T-0130](T-0130-spike-vs-engine-and-runtime.md) | spike | Find .NET 10 and run the engine from Visual Studio | done | high | T-0128 |
| [T-0131](T-0131-vs-project.md) | task | Project, packaging and Windows CI | done | high | T-0128 |
| [T-0132](T-0132-vs-engine-client.md) | task | Engine client, .NET lookup and the CSD output pane | done | high | T-0131 |
| [T-0133](T-0133-vs-diagram-session.md) | task | DiagramSession in C# | done | high | T-0131 |
| [T-0134](T-0134-vs-diagram-editor.md) | task | Diagram editor: factory, WebView2 pane, buffer edits | done | high | T-0132, T-0133 |
| [T-0135](T-0135-vs-keyboard-theme.md) | task | Keyboard and theme in the diagram | done | high | T-0134 |
| [T-0136](T-0136-vs-code-view.md) | task | Code view colouring and Error List | done | high | T-0134 |
| [T-0137](T-0137-vs-settings.md) | task | Settings in Tools → Options | done | high | T-0134 |
| [T-0138](T-0138-vs-phase-19-check.md) | task | Check the local VSIX (user) | done | high | T-0135, T-0136, T-0137 |
| [T-0139](T-0139-spike-roslyn-colouring.md) | spike | Code view colouring with Roslyn (ADR 0014) | done | medium | T-0136 |
| [T-0140](T-0140-vs-roslyn-colouring.md) | task | Code view colouring with Roslyn | done | medium | T-0139 |

## Phase 20 — Visual Studio: commands and public release ([plan](../plan/20-visual-studio-commands-and-release.md))

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0141](T-0141-vs-command-table.md) | task | Command table, engine calls, Restart Engine | done | high | — |
| [T-0142](T-0142-vs-conversion-commands.md) | task | Create .csd, Add to Diagram, Update from Code, Add Referenced Type | done | high | T-0141 |
| [T-0143](T-0143-vs-skeleton.md) | task | Generate C# Skeleton | done | medium | T-0142 |
| [T-0144](T-0144-vs-diagram-commands.md) | task | Export as SVG / Mermaid, Arrange All, Reveal in Diagram | done | high | T-0141 |
| [T-0145](T-0145-vs-marketplace-page.md) | task | Marketplace page and publish manifest | done | medium | T-0144 |
| [T-0146](T-0146-vs-wiki.md) | task | Wiki: Visual Studio | done | low | T-0144 |
| [T-0147](T-0147-release-both.md) | task | Release workflow for both extensions | done | high | T-0145 |
| [T-0148](T-0148-vs-phase-20-check.md) | task | Check the release VSIX (user) | done | high | T-0142, T-0143, T-0144, T-0145, T-0147 |
| [T-0149](T-0149-release-1-1-0.md) | task | Release 1.1.0 | done | high | T-0148 |

## Phase 21 — Polish after the first Visual Studio release ([plan](../plan/21-polish.md))

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0150](T-0150-csd-file-icon.md) | task | File icon for .csd | done | medium | — |
| [T-0151](T-0151-vs-short-description.md) | task | Shorten the Visual Studio short description | done | low | — |
| [T-0152](T-0152-claude-md-visual-studio.md) | task | CLAUDE.md: mention Visual Studio | done | low | — |
| [T-0153](T-0153-github-wiki.md) | task | Move the wiki to GitHub's wiki | done | medium | — |
| [T-0154](T-0154-update-dependencies.md) | chore | Update dependencies | done | medium | — |
| [T-0155](T-0155-remove-wiki-notes.md) | chore | Remove the old wiki files (with the release) | done | low | — |
| [T-0156](T-0156-drag-end-segment-past-box.md) | task | Drag an end segment past its box | done | high | — |
| [T-0157](T-0157-plan-templates-and-qualifiers.md) | spike | Plan templates and qualifiers | done | high | — |
| [T-0158](T-0158-phase-21-check-and-release.md) | task | Check and release phase 21 | done | high | T-0150..T-0157 |

## Phase 22 — Templates and qualifiers ([plan](../plan/22-templates-and-qualifiers.md))

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0159](T-0159-ask-template-and-qualifier-questions.md) | spike | Ask the template and qualifier questions | done | high | T-0158 |
| [T-0160](T-0160-named-qualifiers.md) | task | Named qualifiers, lookups and frozen dictionaries | done | high | T-0159 |
| [T-0161](T-0161-qualified-multiplicity.md) | task | Change the multiplicity of a qualified association | done | medium | T-0160 |
| [T-0162](T-0162-edit-qualifier.md) | task | Add, change and remove a qualifier in the association popup | done | medium | T-0161 |
| [T-0163](T-0163-binding-label.md) | task | Binding label on the line to a generic base type | done | medium | T-0159 |
| [T-0164](T-0164-template-box.md) | task | UML template box as a file setting | done | high | T-0163 |
| [T-0165](T-0165-edit-type-parameters.md) | task | Edit type parameters and constraints in the diagram | done | medium | T-0164 |
| [T-0166](T-0166-templates-qualifiers-docs.md) | task | Guide, Marketplace text and example for templates and qualifiers | done | medium | T-0162, T-0165 |
| [T-0167](T-0167-phase-22-check-and-release.md) | task | Check and release phase 22 | done | high | T-0166 |

## Phase 23 — Room for qualifiers, new wiki ([plan](../plan/23-qualifier-room-and-wiki.md))

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0168](T-0168-boxes-fit-qualifiers.md) | task | Boxes grow to fit their qualifiers | review | high | T-0167 |
| [T-0169](T-0169-restructure-wiki.md) | task | Restructure the wiki, with images | doing | high | T-0167 |
| [T-0170](T-0170-phase-23-check-and-release.md) | task | Check and release phase 23 | todo | high | T-0168, T-0169 |

## Phase 99 — Maintenance

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [T-0109](T-0109-faster-routing.md) | task | Faster automatic routing for big diagrams (parked, needs the user) | todo | low | T-0104 |
| [T-0057](T-0057-release-vsix.md) | chore | Release workflow: VSIX on GitHub Releases | done | medium | — |
| [T-0058](T-0058-untrusted-workspaces.md) | bug | Extension inactive in untrusted folders | done | high | — |
| [T-0059](T-0059-line-end-editing.md) | bug | Line ends: change side, end segments, snapping | done | high | — |
| [T-0060](T-0060-line-end-follow-up.md) | bug | Line ends on corners, side switching, showing hidden members | done | high | T-0059 |
| [T-0061](T-0061-drag-ends-and-no-edge.md) | bug | Drag line ends without selecting; undo No Edge from the diagram | done | high | T-0060 |
| [T-0062](T-0062-end-target-covers-marker.md) | bug | The end drag target covers the whole arrow head | done | high | T-0061 |
| [T-0063](T-0063-reroute-through-box.md) | bug | Collapsing segments: start side follows the line, exact collapse | done | high | T-0062 |
| [T-0064](T-0064-routes-follow-moved-box.md) | bug | Drawn routes follow a moved box | done | high | T-0063 |
| [T-0065](T-0065-draw-ending-inside-box.md) | bug | Drawn route ending inside the box | done | high | T-0064 |
| [T-0066](T-0066-draw-touching-fixed-side.md) | bug | Drawn route touching a fixed side off its position | done | high | T-0065 |
| [T-0067](T-0067-straighten-and-snap-siblings.md) | task | Straighten lines between overlapping boxes; snap to sibling lines | done | medium | T-0066 |
| [T-0068](T-0068-double-click-straighten-colour-grid.md) | task | Straighten on double-click; colour submenu grid | done | medium | T-0067 |

## Bugs

| Id | Type | Title | Status | Priority | Depends on |
|---|---|---|---|---|---|
| [B-0001](B-0001-shared-trunk-whole-units.md) | bug | Lines on one path drawn about a pixel apart | done | high | — |
| [B-0002](B-0002-generated-files-not-in-project.md) | bug | Generated files missing from the project | done | high | — |
| [B-0003](B-0003-faint-lines.md) | bug | Diagram lines too faint in light and dark themes | done | high | — |

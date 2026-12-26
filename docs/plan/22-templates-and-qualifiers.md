# Phase 22 — Templates and qualifiers

> Code: `src/Csd.Core`, `packages/canvas`, both extensions, docs · Status: **done 2026-12-26 (M16)**; 1.3.0 published for both editors

## Goal

Show and edit UML templates (generic types) and qualifiers (keyed associations) in the diagram, in both editors.

## Entry criteria

- Phase 21 signed off and released (proposed order; the user may start this phase earlier).

## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0159](../tasks/T-0159-ask-template-and-qualifier-questions.md) | Ask the user the open questions, record the answers, create the tasks | T-0158 |
| [T-0160](../tasks/T-0160-named-qualifiers.md) | Named qualifiers, lookups and frozen dictionaries | T-0159 |
| [T-0161](../tasks/T-0161-qualified-multiplicity.md) | Change the multiplicity of a qualified association | T-0160 |
| [T-0162](../tasks/T-0162-edit-qualifier.md) | Add, change and remove a qualifier in the association popup | T-0161 |
| [T-0163](../tasks/T-0163-binding-label.md) | Binding label on the line to a generic base type | T-0159 |
| [T-0164](../tasks/T-0164-template-box.md) | UML template box as a file setting | T-0163 |
| [T-0165](../tasks/T-0165-edit-type-parameters.md) | Edit type parameters and constraints in the diagram | T-0164 |
| [T-0166](../tasks/T-0166-templates-qualifiers-docs.md) | Guide, Marketplace text and example for templates and qualifiers | T-0162, T-0165 |
| [T-0167](../tasks/T-0167-phase-22-check-and-release.md) | Check and release phase 22 | T-0166 |

Qualifiers come first: they are smaller, and today's fixed `key` is the bigger gap. T-0163 needs none of them.

Agents: as in phase 21 (implementer, a separate reviewer per PR, green CI before merge).

## Decisions

Answered by the user on 2026-12-23; the options are in [the options paper](22-templates-and-qualifiers-options.md).

| # | Question | Decision |
|---|---|---|
| Q1 | Drawing of a generic type | A file setting: `Repository<T>` by default, UML's dashed box when switched on |
| Q2 | Constraints | In the dashed box only |
| Q3 | Binding on the line to a generic base type | **Always** `«bind» T → Order`, with either drawing (the paper recommended: only with the dashed box), but never `T → T` |
| Q4 | Type parameters editable in the diagram | Yes, as a later step |
| Q5 | Name of the qualifier | A new attribute `[Qualifier("sku")]`, also editable in the association popup |
| Q6 | Qualified types | Dictionaries, lookups and frozen dictionaries |
| Q7 | Convert an association to a qualified one and back | Yes, in the association popup |
| Q8 | Multiplicity of a qualified association | `0..1` and `*` |

Added by the user on 2026-12-23: **several type parameters** and **several qualifiers**. A tuple key, `Dictionary<(string idA, int idB), OtherType>`, is an association with the two qualifiers `idA : string` and `idB : int`; the names come from the type.

Adding a type parameter fills in `object` where the type is used (the user, 2026-12-23).

No ADR is needed: no module, dependency or pattern changes.

## Planned spec changes

- **csd-syntax:** `Qualifier` (member) and the template box setting (file) in 4.2; the header rule in 3.7; the qualified types and the binding label in 5.1. The format version stays 0.2: both attributes are optional additions.
- **diagram-contract:** a label role for the binding and the qualifier's parts and multiplicity (4.1, 4.2); the template box on `Box` (4.1); the setting in `DiagramSettings` (4); canvas edits for the qualifier, the setting and the type parameters, and `setMultiplicity` for qualified associations (5).

## Exit criteria

- All tasks done; `csd-syntax.md` and `diagram-contract.md` describe the new behaviour.
- The user has checked both editors.
- With the user's go-ahead: released for both editors under one version.

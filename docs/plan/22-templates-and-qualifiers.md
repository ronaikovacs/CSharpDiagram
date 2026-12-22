# Phase 22 — Templates and qualifiers

> Code: `src/Csd.Core`, `packages/canvas`, both extensions, docs · Status: **planned** (a phase of its own by the user's decision of 2026-12-22; the content waits for T-0159)

## Goal

Show and edit UML templates (generic types) and qualifiers (keyed associations) in the diagram, in both editors.

## Entry criteria

- Phase 21 signed off and released (proposed order; the user may start this phase earlier).

## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0159](../tasks/T-0159-ask-template-and-qualifier-questions.md) | Ask the user the open questions, record the answers, create the tasks | T-0158 |

**T-0159 comes first; nothing is built before it is done.** The other tasks depend on the answers, so they are created there.

## Rough scope

If the user takes the recommendations in [the options paper](22-templates-and-qualifiers-options.md), in this order:

1. **Qualifiers:** a name of their own (`sku : string`), lookups and frozen dictionaries, multiplicity `0..1` or `*` (Q5, Q6, Q8).
2. **Converting** a normal association to a qualified one and back (Q7).
3. **Showing templates:** UML's dashed box as a file setting, with constraints and the `«bind»` label (Q1–Q3).
4. **Editing templates:** add, rename and remove type parameters and constraints (Q4).
5. The user's check of both editors, and the release.

Agents: as in phase 21 (implementer, a separate reviewer per PR, green CI before merge).

## Exit criteria

- All tasks done; `csd-syntax.md` and `diagram-contract.md` describe the new behaviour.
- The user has checked both editors.
- With the user's go-ahead: released for both editors under one version.

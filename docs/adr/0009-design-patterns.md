# ADR 0009: Design patterns in the engine

- **Status:** Accepted
- **Date:** 2026-12-05

## Context

Patterns are used only where they remove a concrete problem.

## Options

Candidates considered: Facade, Command, Strategy, Visitor, Adapter, Mediator, Observer, Builder.

## Decision

- **Facade** — `Csd.Core.Service`: the engine process and tests need one stable entry point per request instead of wiring modules themselves.
- **Command** — `Csd.Core.Editing`: one handler per canvas edit kind (17 kinds, plus `batch`, which composes them). Each kind has its own rules; isolated handlers are testable alone.
- **Strategy** — `Csd.Core.Diagram`: `IEdgeRouter` and `IAutoLayout`. Spike T-0003 chose our own grid A* router and grid placement; routing still needs tuning (crossings, nudging), and the layout can be swapped for MSAGL's layered layout later (ADR 0010), without touching edge derivation.
- **Visitor** — `Csd.Core.Model`: Roslyn `CSharpSyntaxWalker` subclasses walk the syntax tree for types, members and attributes.
- **Adapter** (after v1) — `Csd.Core.Diagram.Internal`: MSAGL's layered layout behind `IAutoLayout`, so no MSAGL type leaks into the module ([ADR 0010](0010-msagl-for-auto-arrange.md)).
- Not used: **Mediator** and **Observer** (the engine is stateless and request-driven; nothing to notify), **Builder** (records with `with` expressions suffice).

## Consequences

- Each pattern is named in [architecture.md](../architecture.md#patterns) with its problem.
- A new pattern needs a short note in this ADR (or a new ADR) stating the problem it solves.

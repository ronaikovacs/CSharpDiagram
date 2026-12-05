# ADR 0009: Design patterns in the engine

- **Status:** Accepted
- **Date:** 2026-12-05

## Context

Patterns are used only where they remove a concrete problem.

## Options

Candidates considered: Facade, Command, Strategy, Visitor, Mediator, Observer, Builder.

## Decision

- **Facade** — `Csd.Core.Service`: the engine process and tests need one stable entry point per request instead of wiring modules themselves.
- **Command** — `Csd.Core.Editing`: one handler per canvas edit kind (18 kinds). Each kind has its own rules; isolated handlers are testable alone, and `batch` composes them.
- **Strategy** — `Csd.Core.Diagram`: `IEdgeRouter` and `IAutoLayout`. Algorithms will be tuned or replaced (spike T-0003) without touching edge derivation.
- **Visitor** — `Csd.Core.Model`: Roslyn `CSharpSyntaxWalker` subclasses walk the syntax tree for types, members and attributes.
- Not used: **Mediator** and **Observer** (the engine is stateless and request-driven; nothing to notify), **Builder** (records with `with` expressions suffice).

## Consequences

- Each pattern is named in [architecture.md](../architecture.md#patterns) with its problem.
- A new pattern needs a short note in this ADR (or a new ADR) stating the problem it solves.

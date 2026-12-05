# ADR 0001: Engine + canvas + host architecture

- **Status:** Accepted
- **Date:** 2026-12-05

## Context

The editor must run in VS Code first and in Visual Studio later. Parsing needs Roslyn (.NET); VS Code extensions and webviews run JavaScript.

## Options

1. **Engine process + web canvas + thin host per editor.** All logic in a .NET process; the canvas is a web page; the host only wires them.
2. **Everything in TypeScript.** No Roslyn; a hand-written C# subset parser.
3. **Everything in .NET (Blazor WebAssembly canvas, Roslyn in WebAssembly).** One language, but large downloads and slow startup in both editors.

## Decision

Option 1. The engine (`Csd.Core` + `Csd.Engine`) parses, lays out, routes and rewrites; the canvas draws and handles gestures; the host owns the document. The text is the only source of truth. Contract: [diagram-contract.md](../diagram-contract.md). Recorded earlier in [app-decisions.md](../app-decisions.md) (*Architecture*).

## Consequences

- Engine and canvas are reused unchanged by the Visual Studio extension.
- Two languages (C#, TypeScript); the contract types must not drift (ADR 0007).
- Every canvas action is a round trip to the engine; the canvas needs provisional feedback while dragging (diagram-contract 5.3).

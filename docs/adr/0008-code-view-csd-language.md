# ADR 0008: Code view as a csd language; language server later

- **Status:** Accepted
- **Date:** 2026-12-05

## Context

When a `.csd` is opened as code, it should be coloured as C# but without the C# extension's errors for bodiless members and unknown attributes.

## Options

1. **Map `*.csd` to C#.** No work, but spurious errors.
2. **Own `csd` language whose TextMate grammar embeds `source.cs`,** engine diagnostics in the Problems panel.
3. **Language server** with completion, hover and diagnostics.

## Decision

Option 2 for v1. A language server (option 3) is a later module; it would run in the same engine process (ADR 0004). Recorded in [app-decisions.md](../app-decisions.md).

## Consequences

- C# colouring with no C# semantic errors.
- No completion for attribute names in v1.
- Diagnostics are published by the host from `diagram/render` results, so they update while the diagram is open or after the text changes.
- **Visual Studio (amendment 2026-12-21, P-1):** the TextMate grammar did not colour the code view there (T-0129). The Visual Studio host uses a small classifier of its own (keywords, strings, comments, numbers, attributes) in Visual Studio's colours; the Error List takes the place of the Problems panel.
- **Visual Studio (amendment 2026-12-21, ADR 0014):** the small classifier is replaced by colouring with Roslyn's compiler API, with in-memory stubs.

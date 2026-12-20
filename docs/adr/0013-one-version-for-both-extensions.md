# ADR 0013: One version for both extensions

- **Status:** Accepted (user decision, 2026-12-20)
- **Date:** 2026-12-20

## Context

The VS Code and Visual Studio extensions share the engine and the canvas. They can have separate versions or one.

## Options

1. **Separate versions and tags.** A fix for one editor does not release the other.
2. **One shared version and tag.** The same number always means the same engine, canvas and features.

## Decision

Option 2. A tag `v<version>` releases both extensions. The version stays in `packages/vscode/package.json`; the Visual Studio build takes it from there.

## Consequences

- The first Visual Studio release carries the next shared number (planned: 1.1.0), not 1.0.0.
- VS Code can still be released alone until phase 20 publishes the Visual Studio extension. After that a fix for one editor releases both; the changelog says which editor each entry concerns.
- The release workflow builds and checks both packages before it publishes either. Each publish job can be re-run on its own.
- Open VSX stays VS Code only.

# ADR 0006: npm workspaces, esbuild and Vitest

- **Status:** Accepted
- **Date:** 2026-12-05

## Context

The TypeScript side has three parts with different targets: contract types, the canvas (browser) and the extension (Node).

## Options

1. **npm workspaces** (`packages/contract`, `packages/canvas`, `packages/vscode`), esbuild bundling, Vitest tests, `@vscode/test-electron` for a few host integration tests.
2. **One npm package** with two bundles.

## Decision

Option 1. The canvas package has no VS Code dependency, so it can be reused in Visual Studio and developed in a plain browser page (`packages/canvas/dev`).

## Consequences

- Clear boundaries between canvas and host, checked by package dependencies.
- Node.js ≥ 22 is required for development; the lock file (`package-lock.json`) is committed.
- esbuild does not type-check; `npm run typecheck` runs `tsc` separately in CI.

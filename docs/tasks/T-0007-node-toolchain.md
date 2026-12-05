---
id: T-0007
type: chore
phase: 01-planning
module: none
status: done
priority: high
depends-on: []
---

# T-0007: Install Node.js and verify the TypeScript scaffold

## Description

Node.js is not installed on the development machine, so the TypeScript scaffold (`package.json`, `packages/*`) was written but never built. Install Node.js LTS (≥ 22), run `npm install`, fix anything that fails, and commit `package-lock.json` (needed by `npm ci` in CI).

## Acceptance criteria

- [x] `npm install`, `npm run typecheck`, `npm run build`, `npm test` pass at the repo root.
- [x] `package-lock.json` committed.
- [x] The extension starts in the Extension Development Host and shows the placeholder editor for a `.csd`.

## Notes

## Result

Done on 2026-12-05:

- Installed Node.js 26.14.0 LTS (npm 11.21.3) with `winget install OpenJS.NodeJS.LTS`. A new shell is needed for `node` to be on PATH.
- `npm install`, `npm ci`, `npm run typecheck`, `npm run build` and `npm test` pass. `vsce package` produces a VSIX (6 files).
- **Dependency changes** to get `npm audit` to 0 vulnerabilities (all were in dev tools):
  - `vitest` ^3.2 → ^5.1.2 (critical advisories in vitest 3 / tinypool),
  - `esbuild` ^0.25 → ^0.28.2 (one version for our bundles and vitest's),
  - `@vscode/vsce` ^3.6 → ^4.1.1,
  - root `overrides`: `minimatch` ^11.0.10 (vsce 4.1.1 still pulls a vulnerable 10.x; packaging verified with the override).
- npm 11 did not run install scripts of esbuild, `@vscode/vsce-sign` and keytar (not approved by `allowScripts`). Build, tests and packaging work without them; revisit if publishing needs `vsce-sign`.
- `package-lock.json` added (needed by `npm ci` in CI).
- **Extension Development Host** (VS Code 1.149, isolated profile via `--user-data-dir`, the user's extensions via `--extensions-dir`): the extension activates, registers its 5 commands, the `csd` language shows in the status bar with C# colouring from our grammar, and *Reopen Editor With… → CSD Diagram* shows the placeholder page ("CSD diagram editor (protocol 0.1) is not implemented yet.").
- **Open finding for phase 08:** a `.csd` passed on the command line opened in the text editor, not in the diagram editor, although `CSD Diagram` is registered with priority `default`. Check in phase 08 whether opening from the Explorer picks the diagram editor, and whether files opened at startup need handling.
- Launch notes: a dev host started from a shell is forwarded to an already-running VS Code unless `--user-data-dir` is given; VS Code refuses new instances while its own update is pending (restart VS Code first).

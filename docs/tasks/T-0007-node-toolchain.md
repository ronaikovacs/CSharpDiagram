---
id: T-0007
type: chore
phase: 01-planning
module: none
status: todo
priority: high
depends-on: []
---

# T-0007: Install Node.js and verify the TypeScript scaffold

## Description

Node.js is not installed on the development machine, so the TypeScript scaffold (`package.json`, `packages/*`) was written but never built. Install Node.js LTS (≥ 22), run `npm install`, fix anything that fails, and commit `package-lock.json` (needed by `npm ci` in CI).

## Acceptance criteria

- [ ] `npm install`, `npm run typecheck`, `npm run build`, `npm test` pass at the repo root.
- [ ] `package-lock.json` committed.
- [ ] The extension starts in the Extension Development Host and shows the placeholder editor for a `.csd`.

## Notes

## Result

*Filled in when the task is done (spikes: findings, chosen option, links to ADR changes).*

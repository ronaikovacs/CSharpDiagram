# Phase 18 — Public release on the VS Code Marketplace

> Code: `packages/vscode`, `.github/workflows`, repository files · Status: **planned** (2026-12-12), tasks are created when the phase starts

## Goal

Publish CSD as a public VS Code extension, version 1.0.0, that a stranger can find, install and understand.

## Entry criteria

- Phases 15–17 signed off (the user may move this phase earlier; phase 15 is the minimum, because of T-0104).
- The user's decisions below.

## Decisions the user makes first

| # | Question | Notes |
|---|---|---|
| 1 | Licence | e.g. MIT. Today the extension is `UNLICENSED` and the repository has no `LICENSE`. |
| 2 | Make the GitHub repository public? | The Marketplace page links to the repository (issues, source), and relative links and images in the extension README only work when it is public. |
| 3 | Publisher id and display name | The publisher is created by the user on the Marketplace (Microsoft account). The id is part of the extension id (`<publisher>.csd-vscode`) and cannot change later. Today it is the placeholder `csd`. |
| 4 | Also publish to Open VSX? | For VSCodium, Cursor and other VS Code forks. Free, a second token. |

## Steps

| # | Step | Who |
|---|---|---|
| 1 | Licence file, `license` in `package.json`, third-party notices for bundled packages (Roslyn, MSAGL, …) | Claude |
| 2 | Extension README (the Marketplace page): what it does, a PNG screenshot or two (the Marketplace does not allow SVG images), install, a short how-to, links to the wiki | Claude |
| 3 | 128×128 PNG icon, `galleryBanner`, `keywords`, `repository`, `bugs`, `homepage`, final `displayName` and description | Claude drafts, the user picks the icon |
| 4 | `CHANGELOG.md` from 0.1.0 to 1.0.0 (shown on the Marketplace) | Claude |
| 5 | Privacy and security check: no telemetry, no network use except the .NET Install Tool; say so in the README | Claude, reviewer agent |
| 6 | Check on macOS and Linux: CI runs the extension integration tests on all three systems | Claude |
| 7 | Create the Marketplace publisher and a publishing token; store it as the repository secret `VSCE_PAT` (and `OVSX_PAT` for Open VSX) | **the user** |
| 8 | Release workflow publishes on a `v*` tag (stable tags only), after attaching the VSIX to the GitHub release as today | Claude |
| 9 | Hands-on check of the packaged 1.0.0 VSIX in a clean VS Code profile | **the user** |
| 10 | Tag `v1.0.0`; check the Marketplace page and install from it | Claude, with the user's go-ahead |

## Exit criteria

- The extension installs from the Marketplace in a clean VS Code and opens the examples.
- The Marketplace page shows the README, icon, changelog and licence; the wiki links work.

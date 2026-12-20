# Phase 18 — Public release on the VS Code Marketplace

> Code: `packages/vscode`, `.github/workflows`, repository files · Status: **signed off** 2026-12-20 (v1.0.0 on the VS Code Marketplace)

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

Answers (2026-12-15): 1 **MIT**; 2 **public** (made public 2026-12-15); 3 publisher id **`ronaikovacs`** (2026-12-20); 4 **not for now** (2026-12-20; adding the `OVSX_PAT` secret later is enough).

## Steps

| # | Step | Who |
|---|---|---|
| 1 | Licence file, `license` in `package.json`, third-party notices for bundled packages (Roslyn, MSAGL, …) | Claude |
| 2 | Extension README (the Marketplace page): what it does, a PNG screenshot or two (the Marketplace does not allow SVG images), install, a short how-to, links to the wiki | Claude |
| 3 | 128×128 PNG icon, `galleryBanner`, `keywords`, `repository`, `bugs`, `homepage`, final `displayName` and description | Claude drafts, the user picks the icon |
| 4 | `CHANGELOG.md` from 0.1.0 to 1.0.0 (shown on the Marketplace) | Claude |
| 5 | Privacy and security check: no telemetry, no network use except the .NET Install Tool; say so in the README | Claude, reviewer agent |
| 6 | Check on macOS and Linux: CI runs the extension integration tests on all three systems | Claude |
| 7 | Create the Marketplace publisher and its Trusted Publishing policy (and, for Open VSX, the repository secret `OVSX_PAT`) | **the user** |
| 8 | Release workflow publishes on a `v*` tag (stable tags only), after attaching the VSIX to the GitHub release as today | Claude |
| 9 | Hands-on check of the packaged 1.0.0 VSIX in a clean VS Code profile | **the user** |
| 10 | Tag `v1.0.0`; check the Marketplace page and install from it | Claude, with the user's go-ahead |

## Contract (detailed 2026-12-15)

No engine or contract change. Phase 18 changes only packaging and workflows:

- `packages/vscode` gets `README.md` (the Marketplace page), `CHANGELOG.md`, `THIRD-PARTY-NOTICES.md`, `images/icon.png` (128×128) and PNG screenshots; `package.json` gets `icon`, `galleryBanner`, `keywords`, `repository`, `bugs`, `homepage`. `LICENSE` and `license` wait for decision 1.
- CI runs the extension integration tests on Ubuntu, Windows and macOS.
- The release workflow, on a stable `v*` tag, publishes the VSIX it already attached to the GitHub release: to the Marketplace through Trusted Publishing (no token), to Open VSX if the secret `OVSX_PAT` exists.

## Tasks

| Task | What | Depends on |
|---|---|---|
| [T-0119](../tasks/T-0119-third-party-notices.md) | Third-party notices (licence file after decision 1) | — |
| [T-0120](../tasks/T-0120-marketplace-readme.md) | Extension README with screenshots, privacy note | — |
| [T-0121](../tasks/T-0121-icon-and-metadata.md) | Icon and Marketplace fields in `package.json` | — |
| [T-0122](../tasks/T-0122-changelog.md) | `CHANGELOG.md` 0.1.0 → 1.0.0 | — |
| [T-0123](../tasks/T-0123-privacy-check.md) | Privacy and security check | — |
| [T-0124](../tasks/T-0124-ci-three-systems.md) | Extension tests on Windows and macOS in CI | — |
| [T-0125](../tasks/T-0125-publish-workflow.md) | Release workflow publishes when the tokens exist | T-0121 |
| [T-0126](../tasks/T-0126-publisher-and-tokens.md) | Decisions 1–4, publisher, tokens, repository visibility (user) | — |
| [T-0127](../tasks/T-0127-release-1-0-0.md) | Check the 1.0.0 VSIX in a clean profile, release 1.0.0 (user) | all |

## Decisions

The four questions above stay with the user (T-0126). Night decisions (2026-12-15, [report](../reports/2026-12-15-night.md)):

| # | Decision | Task |
|---|---|---|
| D-204 | Untrusted folders stay fully supported: nothing from the workspace runs. | T-0123 |
| D-205 | Icon: draft A (class boxes with an inheritance arrow, purple). | T-0121 |
| D-206 | One README screenshot (canvas only) for now. | T-0120 |
| D-207 | No Marketplace pre-release channel; `-` tags stay GitHub-only. | T-0125 |

## Exit criteria

- The extension installs from the Marketplace in a clean VS Code and opens the examples.
- The Marketplace page shows the README, icon, changelog and licence; the wiki links work.

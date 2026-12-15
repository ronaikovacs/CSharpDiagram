---
id: T-0126
type: chore
phase: 18-public-release
module: repo
status: doing
priority: high
depends-on: []
---

# T-0126: Decisions, publisher and tokens

## Description

The user decides the licence, repository visibility, publisher id and Open VSX; creates the Marketplace publisher and tokens and stores them as repository secrets.

## Acceptance criteria

- [ ] Decisions 1–4 recorded in the phase doc.
- [ ] `publisher` and `LICENSE` updated (Claude, after the decisions).

## Notes

Steps for the user (after the decisions):

1. Marketplace: create the publisher at https://marketplace.visualstudio.com/manage (Microsoft account); create an Azure DevOps personal access token with scope *Marketplace → Manage*, all accessible organizations; add it as repository secret `VSCE_PAT`.
2. Open VSX (if wanted): sign in at https://open-vsx.org with GitHub, sign the publisher agreement, create a token, add it as `OVSX_PAT`; create the namespace once (`npx ovsx create-namespace <publisher> -p <token>`).
3. Tell Claude the publisher id and licence; Claude updates `publisher`, `license`, `LICENSE`, and the release flags (`--skip-license` goes).
- 2026-12-15: licence MIT (`LICENSE` in the root and `packages/vscode`, `license` field; packaging no longer passes `--skip-license`); repository to be made public.
- 2026-12-15: repository made public (the user accepted that early commits show their personal email). README image and wiki links return 200. New commits here use the GitHub noreply address (local git config).

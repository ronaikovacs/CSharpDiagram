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

- [x] Decisions 1–4 recorded in the phase doc.
- [x] `publisher` and `LICENSE` updated (Claude, after the decisions).

## Notes

Steps for the user (rewritten 2026-12-20; no Marketplace token: global Azure DevOps tokens are retired on 2027-01-27):

1. Marketplace: create the publisher at https://marketplace.visualstudio.com/manage. Open it, *Trusted Publishing* → *Create*: repository owner `ronaikovacs`, repository `CSharpDiagram`, workflow `release.yml`, environment empty.
2. Open VSX (if wanted): Eclipse account with the GitHub username filled in (https://accounts.eclipse.org/user/register); log in at https://open-vsx.org with GitHub, link Eclipse, agree to the Publisher Agreement; generate a token; create the namespace (`npx ovsx create-namespace <publisher>`, token in `OVSX_PAT`); store the token as the repository secret `OVSX_PAT`. Trusted publishing works there only from the second version on.
3. Tell Claude the publisher id; Claude updates `publisher`.

- 2026-12-15: licence MIT (`LICENSE` in the root and `packages/vscode`, `license` field; packaging no longer passes `--skip-license`); repository to be made public.
- 2026-12-15: repository made public (the user accepted that early commits show their personal email). README image and wiki links return 200. New commits here use the GitHub noreply address (local git config).
- 2026-12-20: the release workflow publishes to the Marketplace with `vsce publish --oidc`; `VSCE_PAT` is not used. Each registry has its own job, so a failed one can be re-run alone.
- 2026-12-20: the user created the publisher `ronaikovacs`; `publisher` set. The extension id changes from `csd.csd-vscode` to `ronaikovacs.csd-vscode`, so VSIX installs up to 0.6.0 must be uninstalled.
- 2026-12-20: Open VSX skipped for now (decision 4). Left for the user: the Trusted Publishing policy on the Marketplace.

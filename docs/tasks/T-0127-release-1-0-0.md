---
id: T-0127
type: review
phase: 18-public-release
module: vscode
status: done
priority: high
depends-on: [T-0119, T-0120, T-0121, T-0122, T-0123, T-0124, T-0125, T-0126]
---

# T-0127: Check 1.0.0 and release it

## Description

The user checks the packaged 1.0.0 VSIX in a clean VS Code profile; with their go-ahead Claude tags v1.0.0 and checks the Marketplace page and an install from it.

## Acceptance criteria

- [x] Installs from the Marketplace in a clean VS Code and opens the examples.
- [x] Marketplace page shows README, icon, changelog, licence; wiki links work.

## Notes

- **D-208** (2026-12-20): in 2 of about 260 integration test runs on Windows the diagram stayed empty until it was reopened. The log of one shows the engine started, but the webview never sent `ready`. Both runs closed the first tab about 0.1 s after opening it, at VS Code's first start on a fresh machine. 120 starts that waited for the first diagram had no failure. The cause inside the webview start is not proven. The test now waits for the first diagram (so a failing first open is still caught), the extension's log is printed in test runs, and the wiki says to reopen the file. No automatic reload in the extension: it could not be tested.
- 2026-12-20: checked by the user, tagged `v1.0.0`, published with Trusted Publishing (release run 50657307845; Open VSX skipped, no token). The Marketplace lists `ronaikovacs.csd-vscode` 1.0.0 as public and validated; it installs from there into an empty profile.

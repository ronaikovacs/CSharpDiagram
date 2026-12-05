---
id: T-0005
type: spike
phase: 01-planning
module: none
status: doing
priority: medium
depends-on: [T-0007]
---

# T-0005: Drop from the Explorer into a custom-editor webview

## Description

Verify how files dragged from the VS Code Explorer reach a custom text editor's webview: with and without Shift, which data is available (`text/uri-list`, `resourceurls`), drop position, behaviour on Windows/macOS. Also check an alternative: `DocumentDropEditProvider` does not apply to custom editors — confirm.

## Acceptance criteria

- [ ] Minimal extension prototype receiving a drop with file URIs and the drop point.
- [ ] Result section: exact behaviour, required code, UX hint for users (e.g. "hold Shift to drop").
- [ ] app-decisions *Add to diagram* row confirmed or corrected.

## Notes

## Result

*Filled in when the task is done (spikes: findings, chosen option, links to ADR changes).*

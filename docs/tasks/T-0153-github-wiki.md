---
id: T-0153
type: task
phase: 21-polish
module: none
status: doing
priority: medium
depends-on: []
---

# T-0153: Move the wiki to GitHub's wiki

## Description

The user guide moves from `wiki/` in the repository to the [GitHub wiki](https://github.com/ronaikovacs/CSharpDiagram/wiki), with a sidebar. The wiki is its own Git repository (`CSharpDiagram.wiki.git`): edits there have no pull request and no CI.

The files under `wiki/` stay as short "this page moved" notes, because the published 1.1.0 extensions and Marketplace pages link to them.

## Acceptance criteria

- [ ] Every page is in the GitHub wiki; links and the picture work.
- [ ] The old addresses lead to the new pages.
- [ ] README files, `package.json` and the Visual Studio Marketplace page link to the GitHub wiki (on the Marketplaces with the next release).

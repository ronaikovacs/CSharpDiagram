---
id: T-0169
type: task
phase: 23-qualifier-room-and-wiki
module: none
status: doing
priority: high
depends-on: [T-0167]
---

# T-0169: Restructure the wiki, with images

## Description

The [GitHub wiki](https://github.com/ronaikovacs/CSharpDiagram/wiki) gets the user's structure (2026-12-26):

1. **What is CSD**: a C# based description of class diagrams, and an extension that edits it by drag and drop; why it is useful.
2. **How to install**: both editors.
3. **Basic concept**: C# is almost CSD already, it needs `using Csd;` and `[diagram: …]`; code and image, and the first diagram step by step.
4. **Syntax**: an example in code and image for each concept.
5. **Attributes**: the diagram's own, such as `Position`, `From`, `To`, `Draw`.
6. **Diagram editing**: images of the controls and what they do; diagram settings.
7. **File management**: diagram from code, code from diagram, add to diagram, export; where it is in Visual Studio.
8. **Shortcuts** and 9. **Problems and FAQ**.

## Acceptance criteria

- [ ] Every example's code and image match: the images come from the engine and that code.
- [ ] Nothing useful of the old pages is lost; no link is broken, also not from the Marketplace pages.
- [ ] The user has read the draft; then it goes live.

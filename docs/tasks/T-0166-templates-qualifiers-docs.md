---
id: T-0166
type: task
phase: 22-templates-and-qualifiers
module: none
status: review
priority: medium
depends-on: [T-0162, T-0165]
---

# T-0166: Guide, Marketplace text and example for templates and qualifiers

## Description

The GitHub wiki, the changelog and both Marketplace pages describe the new features, with a small example `.csd`. The wiki change is drafted here and pushed with the release.

## Acceptance criteria

- [x] The attribute cheat sheet, the pages on relationships and on working with diagrams, and the shortcuts are covered.
- [x] The example opens without warnings.

## Notes

- The example is [ProductCatalog.csd](../../examples/ProductCatalog/ProductCatalog.csd); tests check that every example opens without warnings and that its C# skeleton compiles.
- The wiki change is [T-0166-wiki.patch](T-0166-wiki.patch): apply it to a clone of the wiki with `git apply` at the release (T-0167), then delete it here.
- The changelog entry is under *Unreleased*; the release gives it its version and date.
- Found while drawing the example: several qualified associations from one small box get overlapping qualifier boxes. The example gives the box a size and its lines fixed ends. Not fixed here.

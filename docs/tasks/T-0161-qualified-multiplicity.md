---
id: T-0161
type: task
phase: 22-templates-and-qualifiers
module: contracts, editing, canvas
status: todo
priority: medium
depends-on: [T-0160]
---

# T-0161: Change the multiplicity of a qualified association

## Description

Decision Q8. The association popup offers `0..1` and `*` for a qualified association; today it is fixed.

- `0..1` writes `Dictionary<K, Product>`, `*` writes `Dictionary<K, List<Product>>`. Another dictionary type (`IReadOnlyDictionary` …) and an existing inner collection are kept.
- `ILookup<K, V>` set to `0..1` becomes `Dictionary<K, V>`.
- `1` stays unavailable: a key may have no value.
- Spec first: `setMultiplicity` and `MemberSpec.multiplicity` in diagram-contract 4.1, 4.2 and 5.2.

## Acceptance criteria

- [ ] Both directions work, with one undo step.
- [ ] `1` is disabled in the popup, and the engine refuses it.
- [ ] The attributes of the member (kind, `Qualifier`, route) stay.

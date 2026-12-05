---
id: T-0004
type: spike
phase: 01-planning
module: none
status: done
priority: high
depends-on: []
---

# T-0004: Generate TypeScript types from C# contract records

## Description

Pick the generator for ADR 0007: C# records in `Csd.Core.Contracts` → `packages/contract/src/*.ts`. Must handle: records, optional properties (omitted, not `null`), string enums in camelCase, discriminated unions (`CanvasEdit` by `kind`, messages by `type`), arrays, nested records. Candidates: own small generator (reflection or Roslyn source reading) as a `dotnet` tool in the repo; TypeGen; NJsonSchema via JSON Schema.

## Acceptance criteria

- [x] Prototype generating `Point`, `Side`, `Edge` and two `CanvasEdit` kinds.
- [x] `System.Text.Json` options that produce matching JSON (polymorphism with `JsonDerivedType` / discriminator).
- [x] Result section: chosen generator, build integration (when it runs, CI drift check).
- [x] ADR 0007 updated with the choice.

## Notes

## Result

Done on 2026-12-05. Code on branch `spike/T-0004-contract-type-generation` (`spikes/T-0004`, never merged): `Contracts.cs` holds sample records, `ContractJson.cs` the serializer options, `TsGenerator.cs` the generator, and `Program.cs` the checks. `out/` holds the generated files.

**Chosen generator: our own small reflection-based generator** (about 150 lines), kept in the repo as `tools/Csd.ContractGen`.

- It reads the public types of `Csd.Core.Contracts` and writes `packages/contract/src/generated.ts`.
- Mapping:
  - **Records** become interfaces.
  - **Enums** become string-literal unions in camelCase.
  - **Abstract records with `[JsonPolymorphic]`** become a union type, plus one interface per `[JsonDerivedType]` with the literal discriminator (`kind: "moveBox"`).
  - **Nullable properties** become optional (`?:`).
  - **`IReadOnlyList<T>`** becomes `T[]`.
  - **XML doc summaries** become JSDoc. This includes `<param>` tags on positional records.
- Anything it cannot map (dictionaries, generics, unknown types) is an error, so gaps are loud.

**Evidence:** all 13 checks pass.

- **C# to JSON:** properties are camelCase, enum values are camelCase (`recordStruct`), and null optionals are omitted. The discriminator comes first, also in nested unions. Messages use the `type` discriminator.
- **JSON to C#:**
  - A discriminator that is not the first property is accepted.
  - The batch round-trips.
  - These are rejected with a `JsonException` (which becomes `invalidEdit`): an unknown `kind`, a missing required property, `null` for a non-nullable property, an integer enum value, and an unknown property.
- **TypeScript:** the generated file and a check file pass `tsc` with the repo's strict `tsconfig.base.json` (`exactOptionalPropertyTypes`). The check file holds JSON serialized by C#, typed as the generated types. `switch` on `kind` narrows correctly.

**Serializer options (`ContractJson.Options`):**

```csharp
new JsonSerializerOptions(JsonSerializerDefaults.Web)          // camelCase, case-insensitive property names
{
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    AllowOutOfOrderMetadataProperties = true,     // "kind"/"type" may come anywhere in objects from TS
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
};
```

**Record conventions for `Csd.Core.Contracts`** (the generator checks the first one):

- **Optional properties** are sealed positional records with optional values as **trailing parameters `T? X = null`**. With `RespectRequiredConstructorParameters`, a nullable parameter without a default is *required* on read. The spike hit this, and the generator now fails on it. As a result, optional properties come last in the generated interfaces, which differs from the order in diagram-contract.md. That does not matter.
- **Unions** are an abstract record with `[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]` and `[JsonDerivedType(typeof(MoveBoxEdit), "moveBox")]`. The C# name is the TypeScript name, e.g. `MoveBoxEdit`, so the generator needs no renaming rule. The spike's suffix rule is dropped.
- **String-literal unions** in the contract (`"from" | "to"`, label roles, text anchors) become C# enums. `owner: "file" | string` stays `string`.
- **Record equality** compares lists by reference, so tests compare JSON or use `SequenceEqual`.
- **Enum names** are read case-insensitively by System.Text.Json (`"To"` is accepted). This is lenient and accepted.

**Not chosen:**

- **NJsonSchema** (C# → JSON Schema → TypeScript, also tried in the spike): the union becomes a base interface with `kind: string` plus `extends`, so there is no discriminated union and no narrowing. Optional properties become required `color: string | undefined`. Enums become TypeScript `enum`s instead of string unions. Fixing this needs templates, which is more work than our own generator.
- **TypeGen:** attribute-driven class/interface output. It has no discriminated unions from `JsonDerivedType` and the same issues with optional properties and enums. Not prototyped.

**Build integration:**

- **Generate:** `npm run generate:contract` (root) runs `dotnet run --project tools/Csd.ContractGen -- packages/contract/src/generated.ts`. `packages/contract/src/index.ts` re-exports it. Run it after changing a contract record; the generated file is committed.
- **Drift check:** a test in `tests/Csd.Core.Tests` (`Contracts/GeneratedTypeScriptTests`) generates into memory and compares the result with the committed file, so `dotnet test` (local and CI) fails on drift. The failure message names the command to run. No extra CI step is needed.
- **Architecture:** `tools/Csd.ContractGen` may use only `Csd.Core.Contracts` (architecture test).

ADR 0007 is updated with the choice.

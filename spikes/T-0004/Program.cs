using System.Text.Json;
using Csd.Core.Contracts;
using NJsonSchema;
using NJsonSchema.CodeGeneration.TypeScript;
using T0004;

Directory.CreateDirectory("out");
var failures = 0;
void Check(string title, bool ok, string detail = "")
{
    if (!ok) failures++;
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {title}{(detail.Length > 0 ? "\n      " + detail : "")}");
}

// 1. Generate TypeScript with the own generator.
var ts = new TsGenerator(typeof(Point).Assembly, "Csd.Core.Contracts").Generate();
File.WriteAllText("out/contract.ts", ts);
Console.WriteLine("=== out/contract.ts written (" + ts.Split('\n').Length + " lines) ===");

// 2. JSON produced by C# matches the contract shape.
var o = ContractJson.Options;
var edge = new Edge("composition:A::b", EdgeKind.Composition, "A", "B",
    [new Point(0, 0), new Point(0, 40)], 1, new Anchor(Side.Top, 0.5, true), new Anchor(Side.Bottom, 0.5, false),
    [new EdgeLabel(LabelRole.RoleName, "b", new Point(3, 20), TextAnchor.Start, false, false)], Member: "A::b");
var edgeJson = JsonSerializer.Serialize(edge, o);
Console.WriteLine("\n=== C# → JSON ===");
Check("camelCase properties, enum values camelCase, null optionals omitted",
    edgeJson.Contains("\"kind\":\"composition\"") && edgeJson.Contains("\"side\":\"top\"") && !edgeJson.Contains("\"route\":") && !edgeJson.Contains("null"), edgeJson);
var recordStruct = JsonSerializer.Serialize(TypeKind.RecordStruct, o);
Check("multi-word enum → \"recordStruct\"", recordStruct == "\"recordStruct\"", recordStruct);

CanvasEdit batch = new Batch([new MoveBox("A", 10, 20), new SetColor("A", null), new SetAnchor("e", EdgeEnd.From, Side.Left, 0.25)]);
var batchJson = JsonSerializer.Serialize(batch, o);
Check("union: discriminator \"kind\" first, nested union members too, optional color omitted",
    batchJson.StartsWith("{\"kind\":\"batch\"") && batchJson.Contains("{\"kind\":\"moveBox\"") && batchJson.Contains("{\"kind\":\"setColor\",\"box\":\"A\"}"), batchJson);
HostToCanvas msg = new SelectMessage("A");
var msgJson = JsonSerializer.Serialize(msg, o);
Check("messages union uses \"type\"", msgJson == "{\"type\":\"select\",\"id\":\"A\"}", msgJson);

// 3. JSON from TypeScript → C#.
Console.WriteLine("\n=== JSON → C# ===");
T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, o)!;
bool Throws<T>(string json, out string message)
{
    try { Read<T>(json); message = "no exception"; return false; }
    catch (JsonException e) { message = e.Message.Split('\n')[0]; return true; }
}
var outOfOrder = Read<CanvasEdit>("{\"edge\":\"e\",\"side\":\"right\",\"kind\":\"setAnchor\",\"end\":\"to\",\"position\":1}");
Check("discriminator not first (as JS object literals may send it)", outOfOrder is SetAnchor { End: EdgeEnd.To, Side: Side.Right }, outOfOrder.ToString());
Check("round trip of the batch equals the original", Read<CanvasEdit>(batchJson) is Batch b && b.Edits.SequenceEqual(((Batch)batch).Edits));
Check("unknown kind → JsonException (→ invalidEdit)", Throws<CanvasEdit>("{\"kind\":\"explode\"}", out var m1), m1);
Check("missing required property → JsonException", Throws<CanvasEdit>("{\"kind\":\"moveBox\",\"box\":\"A\",\"x\":1}", out var m2), m2);
Check("null for non-nullable → JsonException", Throws<CanvasEdit>("{\"kind\":\"moveBox\",\"box\":null,\"x\":1,\"y\":2}", out var m3), m3);
Check("optional property absent → null", Read<CanvasEdit>("{\"kind\":\"setColor\",\"box\":\"A\"}") is SetColor { Color: null });
Check("integer enum rejected", Throws<CanvasEdit>("{\"kind\":\"setAnchor\",\"edge\":\"e\",\"end\":0,\"side\":\"top\",\"position\":1}", out var m4), m4);
Check("PascalCase enum value accepted? (informational)", !Throws<CanvasEdit>("{\"kind\":\"setAnchor\",\"edge\":\"e\",\"end\":\"To\",\"side\":\"top\",\"position\":1}", out var m5), m5);
Check("unknown property rejected", Throws<CanvasEdit>("{\"kind\":\"moveBox\",\"box\":\"A\",\"x\":1,\"y\":2,\"z\":3}", out var m6), m6);

// 4. Emit C#-serialized samples as typed TS constants; tsc proves C# JSON fits the generated TS types.
File.WriteAllText("out/check.ts", $$"""
    import type { CanvasEdit, Edge, HostToCanvas, TypeKind } from "./contract.js";
    export const edge: Edge = {{edgeJson}};
    export const batch: CanvasEdit = {{batchJson}};
    export const msg: HostToCanvas = {{msgJson}};
    export const tk: TypeKind = {{recordStruct}};
    // Narrowing on the discriminator works:
    export function boxOf(e: CanvasEdit): string | undefined {
      switch (e.kind) {
        case "moveBox": case "setColor": return e.box;
        case "batch": return e.edits.length > 0 ? boxOf(e.edits[0]!) : undefined;
        default: return undefined;
      }
    }
    // @ts-expect-error explicit undefined is not allowed for an optional property (exactOptionalPropertyTypes)
    export const bad: CanvasEdit = { kind: "setColor", box: "A", color: undefined };
    """);

// 5. Comparison: NJsonSchema (C# → JSON Schema → TypeScript).
var schema = JsonSchema.FromType<CanvasEdit>(new NJsonSchema.Generation.SystemTextJsonSchemaGeneratorSettings { SerializerOptions = o });
var nj = new TypeScriptGenerator(schema, new TypeScriptGeneratorSettings { TypeStyle = TypeScriptTypeStyle.Interface, TypeScriptVersion = 5.0m }).GenerateFile();
File.WriteAllText("out/njsonschema.ts", nj);
Console.WriteLine("\n=== out/njsonschema.ts written (" + nj.Split('\n').Length + " lines) ===");

Console.WriteLine();
Console.WriteLine(failures == 0 ? "ALL PASS" : $"{failures} FAILED");

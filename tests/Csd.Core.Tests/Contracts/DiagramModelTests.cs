using System.Text.Json;
using System.Text.Json.Nodes;
using Csd.Core.Contracts;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Tests.Contracts;

public class DiagramModelTests
{
    private static string Write<T>(T value) => JsonSerializer.Serialize(value, ContractJson.Options);

    private static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, ContractJson.Options)!;

    private static void AssertJson(string expected, string actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)), $"Expected {expected}\nActual   {actual}");

    private static readonly Range SomeRange = new(new Position(1, 2), new Position(1, 9));

    [Fact]
    public void FixtureRoundTrips()
    {
        var json = File.ReadAllText(Fixtures.PathOf("AbstractFactory.model.json"));

        var result = Read<RenderResult>(json);

        Assert.NotNull(result.Model);
        Assert.Equal(12, result.Model.Boxes.Count);
        Assert.Equal(3, result.Model.Notes.Count);
        AssertJson(json, Write(result));
    }

    [Fact]
    public void BoxWritesAllPropertiesAndOmitsAbsentOptionals()
    {
        var box = new Box(
            "Shop.Order",
            TypeKind.RecordStruct,
            new BoxHeader("Order", Italic: false, Underline: false),
            new Rect(0, 0, 100, 50),
            Positioned: true,
            Sized: false,
            Collapsed: false,
            [new Compartment(CompartmentKind.Attributes, 30, [new MemberLine("Shop.Order::Id", "+ Id : int", false, false, 44, SomeRange, Access.Public)])],
            SomeRange,
            Access.Internal);

        AssertJson(
            """
            {"id":"Shop.Order","kind":"recordStruct","header":{"name":"Order","italic":false,"underline":false},
             "bounds":{"x":0,"y":0,"width":100,"height":50},"positioned":true,"sized":false,"collapsed":false,
             "compartments":[{"kind":"attributes","top":30,"lines":[{"id":"Shop.Order::Id","text":"+ Id : int","italic":false,"underline":false,"baseline":44,
               "source":{"start":{"line":1,"character":2},"end":{"line":1,"character":9}},"access":"public"}]}],
             "source":{"start":{"line":1,"character":2},"end":{"line":1,"character":9}},"access":"internal"}
            """,
            Write(box));
    }

    [Fact]
    public void ConstructorSpecHasNoTypeAndRoundTrips()
    {
        // D-184: a constructor's spec carries access and parameters; its name is the type's name.
        const string json =
            """
            {"id":"Shop.Order::Order(Guid)","text":"+ Order(id : Guid)","italic":false,"underline":false,"baseline":44,
             "source":{"start":{"line":1,"character":2},"end":{"line":1,"character":9}},"access":"public",
             "spec":{"kind":"constructor","name":"Order","access":"public","parameters":[{"name":"id","type":"Guid"}]}}
            """;

        var line = Read<MemberLine>(json);

        Assert.Equal(MemberSpecKind.Constructor, line.Spec!.Kind);
        Assert.Null(line.Spec.Type);
        AssertJson(json, Write(line));
    }

    [Fact]
    public void EdgeWithAllOptionalsRoundTrips()
    {
        const string json =
            """
            {"id":"association:A::B","kind":"association","source":"A","target":"B",
             "points":[{"x":0,"y":0},{"x":0,"y":40},{"x":30,"y":40}],"routed":2,
             "from":{"side":"bottom","position":0.5,"fixed":true},"to":{"side":"left","position":0.25,"fixed":false},
             "labels":[{"role":"ownerMultiplicity","text":"1","position":{"x":3,"y":12},"anchor":"start","underline":false,"moved":false}],
             "member":"A::B","route":[40],"qualifier":{"lines":["key : string"],"bounds":{"x":-10,"y":-16,"width":80,"height":16},"parts":[{"type":"string"}]},
             "access":"privateProtected","canSetMultiplicity":false}
            """;

        var edge = Read<Edge>(json);

        Assert.Equal([40], edge.Route);
        Assert.Equal(LabelRole.OwnerMultiplicity, edge.Labels[0].Role);
        AssertJson(json, Write(edge));
    }

    [Fact]
    public void ModelWithTitleCanvasAndHiddenRoundTrips()
    {
        const string json =
            """
            {"title":"T","canvas":{"width":800,"height":600},"bounds":{"x":0,"y":0,"width":10,"height":10},
             "boxes":[],"edges":[],"notes":[{"id":"note:file#0","text":"a\nb","bounds":{"x":1,"y":2,"width":3,"height":4},"owner":"file"}],
             "hidden":[{"id":"A.B","name":"A.B"}],
             "settings":{"memberStyle":"cSharp","dependencies":["parameter"],"templateBoxes":true,"scopedDependencies":true,"include":["A.*"],"exclude":[]}}
            """;

        AssertJson(json, Write(Read<DiagramModel>(json)));
    }

    [Fact]
    public void RenderResultWithoutModelOmitsIt()
    {
        var result = new RenderResult(7, [new Diagnostic(SomeRange, DiagnosticSeverity.Error, "CS1002", "; expected")]);

        AssertJson(
            """{"documentVersion":7,"diagnostics":[{"range":{"start":{"line":1,"character":2},"end":{"line":1,"character":9}},"severity":"error","code":"CS1002","message":"; expected"}]}""",
            Write(result));
    }

    public static TheoryData<Type, string[]> Enums() => new()
    {
        { typeof(TypeKind), ["class", "interface", "struct", "record", "recordStruct", "enum", "delegate"] },
        { typeof(CompartmentKind), ["attributes", "operations", "literals"] },
        { typeof(EdgeKind), ["generalization", "realization", "association", "aggregation", "composition", "dependency", "nesting"] },
        { typeof(LabelRole), ["roleName", "multiplicity", "ownerMultiplicity", "binding"] },
        { typeof(TextAnchor), ["start", "middle", "end"] },
        { typeof(DiagnosticSeverity), ["error", "warning", "info"] },
    };

    [Theory]
    [MemberData(nameof(Enums))]
    public void EnumValuesMatchTheSpec(Type enumType, string[] expected)
    {
        var written = Enum.GetValues(enumType).Cast<object>()
            .Select(value => JsonSerializer.Serialize(value, enumType, ContractJson.Options).Trim('"'));

        Assert.Equal(expected, written);
    }
}

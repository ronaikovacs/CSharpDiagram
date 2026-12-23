using System.Text.Json;
using System.Text.Json.Nodes;
using Csd.Core.Contracts;

namespace Csd.Core.Tests.Contracts;

public class CanvasEditTests
{
    private static string Write(CanvasEdit edit) => JsonSerializer.Serialize(edit, ContractJson.Options);

    private static CanvasEdit Read(string json) => JsonSerializer.Deserialize<CanvasEdit>(json, ContractJson.Options)!;

    private static void AssertJson(string expected, string actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)), $"Expected {expected}\nActual   {actual}");

    /// <summary>One sample per edit kind of diagram-contract 5.1, with the JSON the spec defines.</summary>
    public static TheoryData<CanvasEdit, string> Cases() => new()
    {
        { new MoveBoxEdit("A", 10, 20.5), """{"kind":"moveBox","box":"A","x":10,"y":20.5}""" },
        { new ResizeBoxEdit("A", 200, 120), """{"kind":"resizeBox","box":"A","width":200,"height":120}""" },
        { new ResetSizeEdit("A"), """{"kind":"resetSize","box":"A"}""" },
        { new SetCollapsedEdit("A", true), """{"kind":"setCollapsed","box":"A","collapsed":true}""" },
        { new SetColorEdit("A", "#ffcc00"), """{"kind":"setColor","box":"A","color":"#ffcc00"}""" },
        { new SetColorEdit("A"), """{"kind":"setColor","box":"A"}""" },
        { new RerouteEdgeEdit("e", [new Point(0, 0), new Point(0, 40), new Point(60, 40)]), """{"kind":"rerouteEdge","edge":"e","points":[{"x":0,"y":0},{"x":0,"y":40},{"x":60,"y":40}]}""" },
        { new ResetRouteEdit("e"), """{"kind":"resetRoute","edge":"e"}""" },
        { new SetAnchorEdit("e", AnchorEnd.To, Side.Left, 0.25), """{"kind":"setAnchor","edge":"e","end":"to","side":"left","position":0.25}""" },
        { new ResetAnchorEdit("e", AnchorEnd.From), """{"kind":"resetAnchor","edge":"e","end":"from"}""" },
        { new MoveLabelEdit("e", 5, 6), """{"kind":"moveLabel","edge":"e","x":5,"y":6}""" },
        { new SetEdgeKindEdit("e", MemberEdgeKind.None), """{"kind":"setEdgeKind","edge":"e","edgeKind":"none"}""" },
        { new AddNoteEdit("file", "a\nb", 1, 2), """{"kind":"addNote","owner":"file","text":"a\nb","x":1,"y":2}""" },
        { new MoveNoteEdit("note:file#0", 3, 4), """{"kind":"moveNote","note":"note:file#0","x":3,"y":4}""" },
        { new SetNoteTextEdit("note:file#0", "t"), """{"kind":"setNoteText","note":"note:file#0","text":"t"}""" },
        { new DeleteNoteEdit("note:file#0"), """{"kind":"deleteNote","note":"note:file#0"}""" },
        { new HideEdit("A::b"), """{"kind":"hide","element":"A::b"}""" },
        { new ShowEdit("A::b"), """{"kind":"show","element":"A::b"}""" },
        { new SetTitleEdit("Shop"), """{"kind":"setTitle","title":"Shop"}""" },
        { new SetTemplateBoxesEdit(true), """{"kind":"setTemplateBoxes","shown":true}""" },
        { new SetMemberStyleEdit(MemberStyle.CSharp), """{"kind":"setMemberStyle","style":"cSharp"}""" },
        { new SetDependenciesEdit([DependencySourceKind.ConstructorParameter, DependencySourceKind.ReturnType]), """{"kind":"setDependencies","sources":["constructorParameter","returnType"]}""" },
        { new SetScopeEdit(["Shop.*"], []), """{"kind":"setScope","include":["Shop.*"],"exclude":[]}""" },
        { new RenameMemberEdit("A::b", "c"), """{"kind":"renameMember","member":"A::b","name":"c"}""" },
        { new SetQualifierEdit("A::b", [new QualifierPart("string", "idA"), new QualifierPart("int")]), """{"kind":"setQualifier","member":"A::b","qualifiers":[{"type":"string","name":"idA"},{"type":"int"}]}""" },
        { new SetMultiplicityEdit("A::b", Multiplicity.ZeroOrOne), """{"kind":"setMultiplicity","member":"A::b","multiplicity":"zeroOrOne"}""" },
        { new SetAccessEdit("A::b", Access.Internal), """{"kind":"setAccess","element":"A::b","access":"internal"}""" },
        { new SetTypeKindEdit("A", TypeShape.RecordStruct), """{"kind":"setTypeKind","box":"A","shape":"recordStruct"}""" },
        { new AddMemberEdit("A", new MemberSpec(MemberSpecKind.Property, "Lines", Access.Public, "Line", Multiplicity.Many, Accessors: PropertyAccessors.GetSet), MemberEdgeKind.Composition), """{"kind":"addMember","box":"A","member":{"kind":"property","name":"Lines","access":"public","type":"Line","multiplicity":"many","accessors":"getSet"},"edgeKind":"composition"}""" },
        { new EditMemberEdit("A::M()", new MemberSpec(MemberSpecKind.Method, "M", Access.Protected, "int", IsStatic: true, Modifier: MemberModifier.Virtual, Parameters: [new ParameterSpec("x", "int")])), """{"kind":"editMember","member":"A::M()","spec":{"kind":"method","name":"M","access":"protected","type":"int","isStatic":true,"modifier":"virtual","parameters":[{"name":"x","type":"int"}]}}""" },
        { new DeleteMemberEdit("A::b"), """{"kind":"deleteMember","member":"A::b"}""" },
        { new AddBaseTypeEdit("A", "B"), """{"kind":"addBaseType","box":"A","base":"B"}""" },
        { new AddTypeEdit(NewTypeShape.RecordStruct, "Point", 10, 20), """{"kind":"addType","shape":"recordStruct","name":"Point","x":10,"y":20}""" },
        { new DeleteTypeEdit("A"), """{"kind":"deleteType","box":"A"}""" },
        { new RemoveBaseTypeEdit("generalization:A->B"), """{"kind":"removeBaseType","edge":"generalization:A->B"}""" },
        { new SetTypeParametersEdit("A", [new("K", "T", "notnull"), new("U")]), """{"kind":"setTypeParameters","box":"A","parameters":[{"name":"K","from":"T","constraints":"notnull"},{"name":"U"}]}""" },
        { new RenameTypeEdit("A", "B"), """{"kind":"renameType","box":"A","name":"B"}""" },
        { new ArrangeEdit(["A", "B"]), """{"kind":"arrange","boxes":["A","B"]}""" },
        { new AddMemberEdit("A", new MemberSpec(MemberSpecKind.Constructor, "A", Access.Public, Parameters: [new ParameterSpec("x", "int")])), """{"kind":"addMember","box":"A","member":{"kind":"constructor","name":"A","access":"public","parameters":[{"name":"x","type":"int"}]}}""" },
        { new BatchEdit([new MoveBoxEdit("A", 1, 2), new HideEdit("B")]), """{"kind":"batch","edits":[{"kind":"moveBox","box":"A","x":1,"y":2},{"kind":"hide","element":"B"}]}""" },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void WritesTheSpecShapeWithTheDiscriminatorFirst(CanvasEdit edit, string expected)
    {
        var json = Write(edit);

        AssertJson(expected, json);
        Assert.StartsWith($$"""{"kind":"{{JsonNode.Parse(expected)!["kind"]}}",""", json, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void RoundTrips(CanvasEdit edit, string json)
    {
        var read = Read(json);

        Assert.Equal(edit.GetType(), read.GetType());
        AssertJson(json, Write(read));
    }

    [Fact]
    public void EveryEditKindHasACase()
    {
        var kinds = typeof(CanvasEdit).Assembly.GetExportedTypes().Where(t => t.BaseType == typeof(CanvasEdit));
        var covered = Cases().Select(row => row[0].GetType());

        Assert.Equal(kinds.OrderBy(t => t.Name), covered.Distinct().OrderBy(t => t.Name));
        Assert.Equal(38, kinds.Count());
    }

    [Fact]
    public void NestedBatchRoundTrips()
    {
        const string json =
            """{"kind":"batch","edits":[{"kind":"batch","edits":[{"kind":"resetSize","box":"A"}]},{"kind":"setColor","box":"B"}]}""";

        var batch = Assert.IsType<BatchEdit>(Read(json));

        var inner = Assert.IsType<BatchEdit>(batch.Edits[0]);
        Assert.IsType<ResetSizeEdit>(inner.Edits[0]);
        AssertJson(json, Write(batch));
    }

    [Fact]
    public void DiscriminatorMayComeLast()
    {
        var edit = Read("""{"edge":"e","side":"right","end":"to","position":1,"kind":"setAnchor"}""");

        Assert.Equal(new SetAnchorEdit("e", AnchorEnd.To, Side.Right, 1), edit);
    }

    [Theory]
    [InlineData("""{"kind":"explode","box":"A"}""")]
    [InlineData("""{"kind":"moveBox","box":"A","x":1}""")]
    [InlineData("""{"kind":"moveBox","box":"A","x":1,"y":2,"z":3}""")]
    [InlineData("""{"kind":"setEdgeKind","edge":"e","edgeKind":"generalization"}""")]
    [InlineData("""{"kind":"batch","edits":[{"kind":"explode"}]}""")]
    [InlineData("""{"kind":"moveBox","Box":"A","x":1,"y":2}""")]
    [InlineData("""{"kind":"moveBox","box":"A","x":"1","y":2}""")]
    public void InvalidEditsAreRejected(string json)
    {
        Assert.Throws<JsonException>(() => Read(json));
    }

    [Theory]
    [InlineData("""{"box":"A","x":1,"y":2}""")]
    [InlineData("""{"Kind":"moveBox","box":"A","x":1,"y":2}""")]
    [InlineData("""{"kind":"batch","edits":[{"box":"A"}]}""")]
    public void MissingDiscriminatorIsRejected(string json)
    {
        // System.Text.Json cannot create the abstract base type and throws NotSupportedException, not JsonException.
        Assert.Throws<NotSupportedException>(() => Read(json));
    }
}

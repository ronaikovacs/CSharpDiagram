using Csd.Core.Contracts;
using Csd.Core.Export;
using Csd.Core.Service;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Tests.Export;

/// <summary><c>MermaidExporter</c> (T-0114, D-196, D-197, D-202).</summary>
public class MermaidExporterTests
{
    private static readonly Range NoRange = new(new Position(0, 0), new Position(0, 0));
    private static readonly DiagramSettings NoSettings = new(MemberStyle.Uml, [], false, false, [], []);

    private static string Mermaid(string text) =>
        CsdService.Export(new ExportParams("file:///a.csd", text, TextMetrics.Default, ExportFormat.Mermaid)).Content;

    [Theory]
    [InlineData("AbstractFactory")]
    [InlineData("UmlDiagrams")]
    [InlineData("ProductCatalog")]
    public void ExamplesMatchTheirGoldenFiles(string name)
    {
        var mermaid = Mermaid(File.ReadAllText(Path.Combine(Fixtures.RepositoryRoot, "examples", name, name + ".csd")));
        var golden = Fixtures.PathOf(Path.Combine("export", name + ".mmd"));
        if (Environment.GetEnvironmentVariable("CSD_UPDATE_GOLDEN") == "1")
        {
            File.WriteAllText(golden, mermaid);
        }

        Assert.Equal(File.ReadAllText(golden).ReplaceLineEndings("\n"), mermaid);
    }

    [Fact]
    public void TypesMembersAndStereotypes()
    {
        const string text = """
            using Csd;
            [diagram: Title("Shop \"main\"")]
            namespace S;
            public interface IRepo<T> { T Find(int id); }
            public abstract class Base { public abstract void Run(); public static int Count; protected List<string> Names { get; } }
            public enum State { Draft, Done }
            [Collapsed] public class Hidden2 { public int X; }
            """;
        var mermaid = Mermaid(text);

        Assert.StartsWith("---\ntitle: \"Shop \\\"main\\\"\"\n---\nclassDiagram\n", mermaid, StringComparison.Ordinal);
        Assert.Contains("  class IRepo_1[\"IRepo#lt;T#gt;\"] {\n    <<interface>>\n    +Find(id : int) T\n  }\n", mermaid, StringComparison.Ordinal);
        Assert.Contains("    <<abstract>>\n", mermaid, StringComparison.Ordinal);
        Assert.Contains("    +Run()*\n", mermaid, StringComparison.Ordinal);
        Assert.Contains("    +Count : int$\n", mermaid, StringComparison.Ordinal);
        Assert.Contains("    #Names : List#lt;string#gt;\n", mermaid, StringComparison.Ordinal);
        Assert.Contains("    <<enumeration>>\n    Draft\n    Done\n", mermaid, StringComparison.Ordinal);
        Assert.Contains("  class Hidden2[\"Hidden2\"]\n", mermaid, StringComparison.Ordinal);
    }

    [Fact]
    public void QualifiersFollowTheRole()
    {
        var mermaid = Mermaid("using Csd; class S { [Qualifier(\"sku\")] public Dictionary<string, P> BySku { get; } public Dictionary<(string idA, int idB), P> ById { get; } } class P {}");

        Assert.Contains("BySku sku : string\n", mermaid, StringComparison.Ordinal);
        Assert.Contains("ById idA : string, idB : int\n", mermaid, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryEdgeKindWithMultiplicitiesAndRoles()
    {
        Edge Edge(EdgeKind kind, params EdgeLabel[] labels) =>
            new(kind.ToString(), kind, "A", "B", [new Point(0, 0), new Point(1, 1)], 0, new Anchor(Side.Right, 0.5, false), new Anchor(Side.Left, 0.5, false), labels);
        EdgeLabel Label(LabelRole role, string text) => new(role, text, new Point(0, 0), TextAnchor.Start, false, false);
        Box Box(string id) => new(id, TypeKind.Class, new BoxHeader(id, false, false), new Rect(0, 0, 10, 10), true, false, false, [], NoRange, Access.Public);
        var model = new DiagramModel(new Rect(0, 0, 1, 1), [Box("A"), Box("B")],
        [
            Edge(EdgeKind.Generalization),
            Edge(EdgeKind.Realization),
            Edge(EdgeKind.Association, Label(LabelRole.RoleName, "items"), Label(LabelRole.Multiplicity, "*"), Label(LabelRole.OwnerMultiplicity, "1")),
            Edge(EdgeKind.Aggregation),
            Edge(EdgeKind.Composition, Label(LabelRole.RoleName, "List<B>")),
            Edge(EdgeKind.Dependency),
            Edge(EdgeKind.Nesting),
        ], [new Note("n1", "free \"note\"\nline 2", new Rect(0, 0, 1, 1), "file"), new Note("n2", "on A", new Rect(0, 0, 1, 1), "A")], [], NoSettings);

        Assert.Equal("""
            classDiagram
              class A["A"]
              class B["B"]
              B <|-- A
              B <|.. A
              A "1" --> "*" B : items
              A o-- B
              A *-- B : List#lt;B#gt;
              A ..> B
              A -- B : nested
              note "free #quot;note#quot;<br>line 2"
              note for A "on A"

            """.ReplaceLineEndings("\n"), MermaidExporter.Export(model));
    }

    [Fact]
    public void MembersWithoutASpecInCSharpStyleComeOutInUmlStyle()
    {
        const string text = """
            using Csd;
            [diagram: MemberStyle(MemberStyleKind.CSharp), Title("C:\\work \"x\"")]
            namespace S;
            public struct Money
            {
                public int this[int i] { get; set; }
                public static Money operator +(Money a, Money b);
            }
            [Note("Holds List<int>", 0, 120)]
            public class note { }
            """;
        var mermaid = Mermaid(text);

        Assert.StartsWith("---\ntitle: \"C:\\\\work \\\"x\\\"\"\n---\n", mermaid, StringComparison.Ordinal);
        Assert.DoesNotContain("{ get", mermaid, StringComparison.Ordinal);
        Assert.DoesNotContain("public", mermaid, StringComparison.Ordinal);
        Assert.Contains("    +int this[int i]\n", mermaid, StringComparison.Ordinal);
        Assert.Contains("    +Money operator +(Money a, Money b)$\n", mermaid, StringComparison.Ordinal);
        Assert.Contains("class T_note[\"note\"]", mermaid, StringComparison.Ordinal);
        Assert.Contains("note for T_note \"Holds List#lt;int#gt;\"", mermaid, StringComparison.Ordinal);
    }

    [Fact]
    public void IdsAreMermaidSafeAndUnique()
    {
        Box Box(string id) => new(id, TypeKind.Class, new BoxHeader("X", false, false), new Rect(0, 0, 10, 10), true, false, false, [], NoRange, Access.Public);
        var mermaid = MermaidExporter.Export(new DiagramModel(new Rect(0, 0, 1, 1), [Box("S.A`1"), Box("S.A+1"), Box("1"), Box("N.B"), Box("M.B")], [], [], [], NoSettings));

        Assert.Contains("class A_1[", mermaid, StringComparison.Ordinal);
        Assert.Contains("class A_1_2[", mermaid, StringComparison.Ordinal);
        Assert.Contains("class T_1[", mermaid, StringComparison.Ordinal);
        Assert.Contains("class N_B[", mermaid, StringComparison.Ordinal);
        Assert.Contains("class M_B[", mermaid, StringComparison.Ordinal);
    }
}

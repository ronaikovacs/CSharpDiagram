using System.Text.Json;
using System.Xml.Linq;
using Csd.Core.Contracts;
using Csd.Core.Export;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Tests.Export;

/// <summary><c>SvgExporter</c> (app-decisions <em>Export</em>, D-79, T-0054).</summary>
public class SvgExporterTests
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private static readonly string Golden = Fixtures.PathOf(Path.Combine("export", "AbstractFactory.svg"));
    private static readonly Range NoRange = new(new Position(0, 0), new Position(0, 0));

    private static DiagramModel FixtureModel() =>
        JsonSerializer.Deserialize<RenderResult>(File.ReadAllText(Fixtures.PathOf("AbstractFactory.model.json")), ContractJson.Options)!.Model!;

    private static readonly DiagramSettings NoSettings = new(MemberStyle.Uml, [], false, false, [], []);

    private static DiagramModel Model(IReadOnlyList<Box>? boxes = null, IReadOnlyList<Edge>? edges = null, IReadOnlyList<Note>? notes = null, string? title = null) =>
        new(new Rect(0, 0, 200, 100), boxes ?? [], edges ?? [], notes ?? [], [], NoSettings, title);

    private static Box Box(string id, Rect bounds, bool collapsed = false, string? fill = null, string? doc = null, BoxHeader? header = null, IReadOnlyList<Compartment>? compartments = null) =>
        new(id, TypeKind.Class, header ?? new BoxHeader(id, false, false), bounds, true, false, collapsed, compartments ?? [], NoRange, Access.Public, fill, doc);

    private static XElement Export(DiagramModel model) => XElement.Parse(SvgExporter.Export(model, TextMetrics.Default));

    private static IEnumerable<XElement> All(XElement root, string name) => root.Descendants(Svg + name);

    [Fact]
    public void AbstractFactoryMatchesTheGoldenFile()
    {
        var svg = SvgExporter.Export(FixtureModel(), TextMetrics.Default);
        if (Environment.GetEnvironmentVariable("CSD_UPDATE_GOLDEN") == "1")
        {
            File.WriteAllText(Golden, svg);
        }

        Assert.Equal(File.ReadAllText(Golden).ReplaceLineEndings("\n"), svg);
    }

    [Fact]
    public void AbstractFactoryDrawsEveryBoxEdgeAndMember()
    {
        var model = FixtureModel();
        var root = Export(model);
        var texts = All(root, "text").Select(t => t.Nodes().OfType<XText>().Single().Value).ToList();

        Assert.Equal(model.Boxes.Count, All(root, "g").Count(g => ((string?)g.Attribute("class"))?.StartsWith("csd-box ", StringComparison.Ordinal) == true));
        Assert.Equal(model.Edges.Count, All(root, "g").Count(g => ((string?)g.Attribute("class"))?.StartsWith("csd-edge ", StringComparison.Ordinal) == true));
        Assert.All(model.Boxes, b => Assert.Contains(b.Header.Name, texts));
        Assert.All(model.Boxes.SelectMany(b => b.Compartments).SelectMany(c => c.Lines), l => Assert.Contains(l.Text, texts));
        Assert.Equal("Abstract Factory", (string?)root.Element(Svg + "title"));
    }

    [Fact]
    public void TheFileIsStandalone()
    {
        var svg = SvgExporter.Export(FixtureModel(), TextMetrics.Default);
        var root = XElement.Parse(svg);

        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<svg", svg, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", svg, StringComparison.Ordinal);
        Assert.DoesNotContain("href", svg, StringComparison.Ordinal);
        Assert.DoesNotContain("@import", svg, StringComparison.Ordinal);
        Assert.DoesNotContain("var(", svg, StringComparison.Ordinal);
        Assert.DoesNotContain("data-", svg, StringComparison.Ordinal);
        Assert.All(root.DescendantsAndSelf().Attributes().Where(a => a.Value.Contains("url(", StringComparison.Ordinal)), a => Assert.StartsWith("url(#", a.Value, StringComparison.Ordinal));
        Assert.Equal(root.Attribute("width")!.Value, root.Attribute("viewBox")!.Value.Split(' ')[2]);
        Assert.Equal(root.Attribute("height")!.Value, root.Attribute("viewBox")!.Value.Split(' ')[3]);
    }

    [Fact]
    public void TextIsEscaped()
    {
        var box = Box("A", new Rect(10, 10, 100, 40), doc: "a < b & c", header: new BoxHeader("Repository<T>", true, true, "interface"));

        var svg = SvgExporter.Export(Model([box], title: "\"Q\" & <A>"), TextMetrics.Default);
        var root = XElement.Parse(svg);

        Assert.Contains("Repository&lt;T&gt;", svg, StringComparison.Ordinal);
        Assert.Equal("\"Q\" & <A>", (string?)root.Element(Svg + "title"));
        var name = All(root, "text").Single(t => t.Value == "Repository<T>");
        Assert.Equal("csd-name csd-italic csd-underline", (string?)name.Attribute("class"));
        Assert.Equal("«interface»", All(root, "text").First().Value);
        Assert.Equal("a < b & c", All(root, "g").Single(g => g.Attribute("class")?.Value.StartsWith("csd-box ", StringComparison.Ordinal) == true).Element(Svg + "title")!.Value);
    }

    [Fact]
    public void CollapsedBoxesShowOnlyTheHeaderAndFilledBoxesTheirColour()
    {
        var members = new Compartment(CompartmentKind.Operations, 24, [new MemberLine("A::M()", "+ M()", false, false, 40, NoRange, Access.Public, "Does it.")]);
        var collapsed = Box("A", new Rect(0, 0, 100, 24), collapsed: true, compartments: [members]);
        var filled = Box("B", new Rect(0, 50, 100, 50), fill: "#e0f0ff", compartments: [members]);

        var root = Export(Model([collapsed, filled]));
        var groups = All(root, "g").Where(g => g.Attribute("class")?.Value.StartsWith("csd-box ", StringComparison.Ordinal) == true).ToList();

        Assert.Empty(groups[0].Elements(Svg + "line"));
        Assert.Single(groups[0].Elements(Svg + "text"));
        Assert.Equal("csd-box csd-kind-class csd-filled", (string?)groups[1].Attribute("class"));
        Assert.Equal("fill:#e0f0ff", (string?)groups[1].Element(Svg + "rect")!.Attribute("style"));
        var member = groups[1].Elements(Svg + "text").Last();
        Assert.Equal("+ M()", member.Nodes().OfType<XText>().Single().Value);
        Assert.Equal("Does it.", member.Element(Svg + "title")!.Value);
        Assert.Equal("8", (string?)member.Attribute("x"));
        Assert.Equal("90", (string?)member.Attribute("y"));
    }

    [Fact]
    public void EdgesHaveMarkersLabelsAndQualifiers()
    {
        var anchor = new Anchor(Side.Right, 0.5, false);
        var labels = new List<EdgeLabel> { new(LabelRole.RoleName, "items", new Point(50, 10), TextAnchor.End, true, false) };
        var composition = new Edge("E1", EdgeKind.Composition, "A", "B", [new Point(0, 0), new Point(100, 0)], 0, anchor, anchor, labels,
            Qualifier: new Qualifier(["key"], new Rect(0, -10, 30, 20), [new QualifierPart("string")]));
        var dependency = new Edge("E2", EdgeKind.Dependency, "A", "B", [new Point(0, 0), new Point(0, 0.12345), new Point(-0.0001, 50)], 0, anchor, anchor, []);

        var root = Export(Model(edges: [composition, dependency]));
        var paths = All(root, "g").Where(g => g.Attribute("class")?.Value.StartsWith("csd-edge ", StringComparison.Ordinal) == true).Select(g => g.Element(Svg + "path")!).ToList();

        Assert.Null(paths[0].Attribute("marker-start"));
        var diamond = Assert.Single(All(root, "path"), p => (string?)p.Attribute("marker-start") == "url(#csd-diamond-filled)" && ((string?)p.Attribute("class"))!.Contains("csd-marker-carrier", StringComparison.Ordinal));
        Assert.Equal("M30,0 L100,0", (string?)diamond.Attribute("d")); // beyond the qualifier box
        Assert.Null(paths[0].Attribute("marker-end"));
        Assert.Equal("csd-line", (string?)paths[0].Attribute("class"));
        Assert.Equal("url(#csd-arrow)", (string?)paths[1].Attribute("marker-end"));
        Assert.Equal("csd-line csd-dashed", (string?)paths[1].Attribute("class"));
        Assert.Equal("M0,0 L0,0.123 L0,50", (string?)paths[1].Attribute("d"));
        var label = All(root, "text").Single(t => t.Value == "items");
        Assert.Equal("end", (string?)label.Attribute("text-anchor"));
        Assert.Equal("csd-label csd-underline", (string?)label.Attribute("class"));
        Assert.Contains(All(root, "rect"), r => (string?)r.Attribute("class") == "csd-qualifier");
        Assert.Equal("4", (string?)All(root, "text").Single(t => t.Value == "key").Attribute("y"));
    }

    [Fact]
    public void SeveralQualifiersAreSeveralLines()
    {
        var anchor = new Anchor(Side.Right, 0.5, false);
        var edge = new Edge("E1", EdgeKind.Association, "A", "B", [new Point(0, 0), new Point(100, 0)], 0, anchor, anchor, [],
            Qualifier: new Qualifier(["idA : string", "idB : int"], new Rect(0, -20, 90, 40), []));

        var texts = All(Export(Model(edges: [edge])), "text").ToList();

        Assert.Equal([("idA : string", "-6"), ("idB : int", "14")], texts.Select(t => (t.Value, (string?)t.Attribute("y"))));
    }

    [Fact]
    public void ADiamondStandsPastTheQualifierBoxAlsoAfterAShortWrittenPath()
    {
        var anchor = new Anchor(Side.Right, 0.5, false);
        var edge = new Edge("E1", EdgeKind.Composition, "A", "B", [new Point(10, 0), new Point(60, 0), new Point(200, 0), new Point(200, 50)], 2, anchor, anchor, [],
            Qualifier: new Qualifier(["key : int"], new Rect(10, -10, 90, 20), []));

        var marker = Assert.Single(All(Export(Model(edges: [edge])), "path"), p => p.Attribute("marker-start") is not null);

        Assert.Equal("M100,0 L200,0", (string?)marker.Attribute("d"));
    }

    [Fact]
    public void NotesHaveTheirShapeLinesAndConnector()
    {
        var note = new Note("N", "first\nsecond", new Rect(10, 20, 80, 40), "A", [new Point(0, 0), new Point(10, 30)]);
        var fileNote = new Note("F", "file", new Rect(100, 20, 80, 24), "file");

        var root = Export(Model(notes: [note, fileNote]));
        var groups = All(root, "g").Where(g => (string?)g.Attribute("class") == "csd-note").ToList();

        Assert.Equal("csd-note-connector", (string?)groups[0].Elements(Svg + "path").First().Attribute("class"));
        Assert.Equal(["first", "second"], groups[0].Elements(Svg + "text").Select(t => t.Value));
        Assert.Single(groups[1].Elements(Svg + "path"));
    }

    [Fact]
    public void AnEmptyModelIsAnEmptyDrawing()
    {
        var root = Export(Model());

        Assert.Equal("-20 -20 240 140", (string?)root.Attribute("viewBox"));
        Assert.Null(root.Element(Svg + "title"));
        Assert.Empty(All(root, "text"));
    }

    [Fact]
    public void TheFixedCanvasSizeAndNegativeBoundsWidenTheViewBox()
    {
        var model = new DiagramModel(new Rect(-50, 10, 100, 100), [], [], [], [], NoSettings, Canvas: new CanvasSize(400, 300));

        Assert.Equal("-70 -10 490 330", (string?)Export(model).Attribute("viewBox"));
    }

    [Fact]
    public void TheMetricsSetTheFont()
    {
        var metrics = TextMetrics.Default with { FontFamily = "Cascadia Mono", FontSize = 13 };

        var root = XElement.Parse(SvgExporter.Export(Model(), metrics));

        Assert.Equal("Cascadia Mono", (string?)root.Attribute("font-family"));
        Assert.Equal("13", (string?)root.Attribute("font-size"));
    }
}

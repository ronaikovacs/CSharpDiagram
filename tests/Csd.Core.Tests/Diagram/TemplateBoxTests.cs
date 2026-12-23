using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Diagram.Internal;
using Csd.Core.Export;
using Csd.Core.Model;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Diagram;

/// <summary>Dashed template boxes (csd-syntax 3.7, T-0164).</summary>
public class TemplateBoxTests
{
    private const string On = "[diagram: ShowTemplateBoxes]\n";

    private static readonly LabelPlacer Labels = new(new TextMeasurer(TextMetrics.Default));

    private static DiagramModel Build(string body, string file = On)
    {
        var parsed = CsdParser.Parse($"using Csd;\n{file}namespace S;\n{body}");
        var result = DiagramBuilder.Build(parsed, TextMetrics.Default);
        Assert.Empty(result.Diagnostics);
        return result.Model;
    }

    private static bool Overlap(Rect a, Rect b) => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    [Theory]
    [InlineData("class Repo<T> {}", "T")]
    [InlineData("class Repo<T> where T : class,  IEntity, new() {}", "T : class, IEntity, new()")]
    [InlineData("interface IMap<in TKey, out TValue> where TValue : IEntity where TKey : notnull {}", "TKey : notnull|TValue : IEntity")]
    [InlineData("struct Triple<A, B, C> where B : struct {}", "A|B : struct|C")]
    [InlineData("delegate T Make<T>() where T : new();", "T : new()")]
    [InlineData("partial class Repo<T> {} partial class Repo<T> where T : IEntity {}", "T : IEntity")]
    public void OneLinePerTypeParameter(string body, string lines)
    {
        var box = Assert.Single(Build(body).Boxes);

        Assert.Equal(lines.Split('|'), box.Template!.Lines);
        Assert.DoesNotContain('<', box.Header.Name);
        Assert.Equal(lines.Split('|'), box.TypeParameters!.Select(p => p.Constraints is null ? p.Name : $"{p.Name} : {p.Constraints}"));
    }

    [Fact]
    public void OffByDefaultAndOnlyOnGenericTypes()
    {
        var off = Assert.Single(Build("class Repo<T> where T : new() {}", "").Boxes);
        Assert.Null(off.Template);
        Assert.Equal("Repo<T>", off.Header.Name);
        Assert.Equal([new TypeParameter("T", "new()")], off.TypeParameters);

        var plain = Assert.Single(Build("class Order {}").Boxes);
        Assert.Null(plain.Template);
        Assert.Null(plain.TypeParameters);
    }

    [Theory]
    [InlineData("class R<T> {}")]
    [InlineData("class Repository<T> where T : class, IEntity, IComparable<T>, new() {}")]
    [InlineData("[Size(400, 30)] class Repository<T, U, V> { int a; }")]
    public void ItSitsOnTheTopRightCornerAndLeavesTheMiddleFree(string body)
    {
        var box = Assert.Single(Build("[Position(100, 100)] " + body).Boxes);
        var (b, t) = (box.Bounds, box.Template!.Bounds);

        Assert.Equal((100, 100), (b.X, b.Y));
        Assert.True(t.X >= b.X + (b.Width / 2) + 12);
        Assert.True(t.X + t.Width >= b.X + b.Width + TextMetrics.Default.Padding);
        Assert.InRange(t.Y + t.Height, b.Y, b.Y + (TextMetrics.Default.Padding / 2));
        Assert.All([t.X, t.Y, t.Width, t.Height], v => Assert.Equal(Math.Round(v), v));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" where T : class, IEntity, new()")]
    public void LinesAndTextsKeepClearOfIt(string constraints)
    {
        var model = Build($$"""
            [Position(300, 300)] class Repo<T>{{constraints}} { public Left Left; public Above Above; public Right Right; }
            [Position(40, 300)] class Left { public Repo<int> Uses; }
            [Position(300, 40)] class Above { public Repo<int> Many; public Repo<int> More; }
            [Position(700, 300)] class Right { public Repo<int> Back; }
            [Position(520, 60)] class Derived : Repo<Right> { }
            """);
        var template = model.Boxes[0].Template!.Bounds;

        foreach (var edge in model.Edges)
        {
            Assert.All(edge.Points.Zip(edge.Points.Skip(1)), s => Assert.False(
                Overlap(template, new Rect(Math.Min(s.First.X, s.Second.X), Math.Min(s.First.Y, s.Second.Y), Math.Abs(s.First.X - s.Second.X), Math.Abs(s.First.Y - s.Second.Y))), $"{edge.Id} crosses the template box"));
            Assert.All(edge.Labels, l => Assert.False(Overlap(template, Labels.Bounds(l)), $"{l.Text} is under the template box"));
        }
    }

    [Theory]
    [InlineData("Right", 400, 200)]
    [InlineData("Top", 60, 20)]
    public void AQualifierBoxStepsAside(string side, int x, int y)
    {
        var model = Build($"[Position(60, 200)] class Tiny<A, B, C> {{ [From(Side.{side})] public Dictionary<(string idA, int idB), Target> Items; }} [Position({x}, {y})] class Target {{ }}");
        var edge = Assert.Single(model.Edges);
        var (q, start) = (edge.Qualifier!.Bounds, edge.Points[0]);

        Assert.False(Overlap(q, model.Boxes[0].Template!.Bounds));
        Assert.True(start.X >= q.X && start.X <= q.X + q.Width && start.Y >= q.Y && start.Y <= q.Y + q.Height);
    }

    [Fact]
    public void UnpositionedBoxesAndArrangeLeaveRoomForIt()
    {
        var model = Build(string.Join('\n', Enumerable.Range(0, 9).Select(i => $"class C{i}<T, U> where T : class, IEntity, new() {{ C{(i * 4) % 9}<int, int> Next; }}")));
        Check(model.Boxes);

        var arranged = Arrangement.Layered(model);
        Check([.. model.Boxes.Select(b => b with
        {
            Bounds = b.Bounds with { X = arranged[b.Id].X, Y = arranged[b.Id].Y },
            Template = b.Template! with { Bounds = b.Template.Bounds with { X = b.Template.Bounds.X + arranged[b.Id].X - b.Bounds.X, Y = b.Template.Bounds.Y + arranged[b.Id].Y - b.Bounds.Y } },
        })]);

        static void Check(IReadOnlyList<Box> boxes)
        {
            Assert.All(boxes, b => Assert.True(b.Template!.Bounds.Y >= 0));
            Assert.All(boxes, b => Assert.DoesNotContain(boxes, o => o.Id != b.Id && (Overlap(b.Template!.Bounds, o.Bounds) || Overlap(b.Template.Bounds, o.Template!.Bounds))));
        }
    }

    [Fact]
    public void ThePictureIncludesIt()
    {
        var model = Build("[Position(40, 100)] class Repo<T> where T : class, IEntity, new() {}");
        var (b, t) = (model.Bounds, model.Boxes[0].Template!.Bounds);

        Assert.Equal((t.Y, t.X + t.Width), (b.Y, b.X + b.Width));
        var svg = SvgExporter.Export(model, TextMetrics.Default);
        Assert.Contains("class=\"csd-template\"", svg, StringComparison.Ordinal);
        Assert.Contains(">T : class, IEntity, new()</text>", svg, StringComparison.Ordinal);
    }

    [Fact]
    public void MermaidIsTheSameWithAndWithout()
    {
        const string body = "class Map<K, V> where K : notnull {} class Orders : Map<string, int> {}";

        Assert.Equal(MermaidExporter.Export(Build(body, "")), MermaidExporter.Export(Build(body)));
    }

    [Fact]
    public void TheEditAddsAndRemovesTheSetting()
    {
        const string text = "using Csd;\n[diagram: Title(\"t\")]\nnamespace S;\nclass Repo<T> { }\n";

        var on = Apply(text, new SetTemplateBoxesEdit(true));
        Assert.Equal("using Csd;\n[diagram: Title(\"t\"), ShowTemplateBoxes]\nnamespace S;\nclass Repo<T> { }\n", on);
        Assert.Equal(on, Apply(on, new SetTemplateBoxesEdit(true)));
        Assert.Equal(text, Apply(on, new SetTemplateBoxesEdit(false)));
        Assert.Equal(text, Apply(text, new SetTemplateBoxesEdit(false)));
    }
}

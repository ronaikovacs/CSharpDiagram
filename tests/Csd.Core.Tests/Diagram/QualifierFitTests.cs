using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Diagram.Internal;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

/// <summary>Boxes grow so that their qualifier boxes do not overlap (csd-syntax 5.1, T-0168).</summary>
public class QualifierFitTests
{
    private static DiagramModel Build(string body, string settings = "") =>
        DiagramBuilder.Build(CsdParser.Parse($"using Csd;\n{settings}\nnamespace S;\n{body}"), TextMetrics.Default).Model;

    private static bool Overlap(Rect a, Rect b) => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    private static Box Box(DiagramModel model, string name) => model.Boxes.Single(b => b.Header.Name.StartsWith(name, StringComparison.Ordinal));

    /// <summary>Without half a unit on each side: anchors are whole units, so two boxes can share their border.</summary>
    private static Rect Inner(Edge e) => new(e.Qualifier!.Bounds.X + 0.5, e.Qualifier.Bounds.Y + 0.5, e.Qualifier.Bounds.Width - 1, e.Qualifier.Bounds.Height - 1);

    /// <summary>The qualifiers of one box do not overlap and stay on the side they are on.</summary>
    private static void AssertClear(DiagramModel model)
    {
        var qualified = model.Edges.Where(e => e.Qualifier is not null).ToList();
        Assert.All(qualified, a => Assert.All(qualified.Where(b => b != a && b.Source == a.Source), b => Assert.False(Overlap(Inner(a), Inner(b)), $"{a.Id} {Inner(a)} and {b.Id} {Inner(b)} on {model.Boxes.Single(x => x.Id == a.Source).Bounds}")));
        foreach (var e in qualified.Where(e => !e.From.Fixed))
        {
            var (q, box) = (e.Qualifier!.Bounds, model.Boxes.Single(b => b.Id == e.Source).Bounds);
            Assert.True(
                e.From.Side is Side.Left or Side.Right ? q.Y >= box.Y - 1 && q.Y + q.Height <= box.Y + box.Height + 1 : q.X >= box.X - 1 && q.X + q.Width <= box.X + box.Width + 1,
                $"{e.Id} sticks out");
        }
    }

    /// <summary>More lines than sides, so that some share one wherever the target is.</summary>
    [Theory]
    [InlineData(500, 200)]
    [InlineData(40, 600)]
    [InlineData(40, -400)]
    [InlineData(-500, 200)]
    [InlineData(400, 500)]
    public void ABoxWithoutSizeGrows(int x, int y)
    {
        var members = string.Join(' ', Enumerable.Range(0, 9).Select(i => i % 3 == 0 ? $"Dictionary<(string shelf, int slot), Product> P{i};" : $"Dictionary<string, Product> P{i};"));
        var model = Build($"[Position(40, 200)] class Catalog {{ {members} }} [Position({x}, {y})] class Product {{ int A; int B; int C; }}");
        var box = Box(model, "Catalog");

        AssertClear(model);
        Assert.True(model.Edges.GroupBy(e => e.From.Side).Max(g => g.Count()) > 2);
        Assert.Equal((40, 200, false), (box.Bounds.X, box.Bounds.Y, box.Sized));
    }

    [Fact]
    public void ItGrowsOnlyAsFarAsNeeded()
    {
        var model = Build("""
            [Position(40, 200)] class Catalog { [From(Side.Right, 0.25)] Dictionary<string, Product> A; [From(Side.Right, 0.75)] Dictionary<int, Product> B; }
            [Position(500, 200)] class Product {}
            """);
        var (a, b) = (model.Edges[0].Qualifier!.Bounds, model.Edges[1].Qualifier!.Bounds);

        Assert.InRange(b.Y - a.Y - a.Height, SideFit.Gap - 1, SideFit.Gap + 1);
    }

    [Fact]
    public void SeveralLinesOfOneQualifierFitToo()
    {
        var box = Box(Build("[Position(40, 200)] class A { Dictionary<(int a, int b, int c), B> M; } [Position(500, 200)] class B {}"), "A").Bounds;

        Assert.Equal(Math.Ceiling((3 * TextMetrics.Default.LineHeight) + (TextMetrics.Default.Padding / 2) + (2 * SideFit.Gap)), box.Height);
    }

    [Fact]
    public void ItGrowsBeyondAWrittenSize()
    {
        var model = Build("""
            [Position(40, 200), Size(120, 40)] class Catalog { [From(Side.Right, 0.3)] Dictionary<string, Product> A; [From(Side.Right, 0.7)] Dictionary<int, Product> B; }
            [Position(500, 200)] class Product {}
            """);
        var box = Box(model, "Catalog");

        AssertClear(model);
        Assert.True(box.Sized);
        Assert.Equal(120, box.Bounds.Width);
        Assert.True(box.Bounds.Height > 40);
    }

    [Theory]
    [InlineData("[From(Side.Right, 0.33)]", "", "")]
    [InlineData("[From(Side.Right, 0.5)]", "", "")]
    [InlineData("", "[From(Side.Right, 0.9)]", "")]
    [InlineData("[From(Side.Right, 0.2)]", "[From(Side.Right, 0.6)]", "")]
    [InlineData("[From(Side.Right, 0.2)]", "[From(Side.Right, 0.5)]", "[From(Side.Right, 0.8)]")]
    [InlineData("[From(Side.Right, 0.3)]", "[From(Side.Right, 0.5)]", "[From(Side.Right, 0.7)]")]
    public void WrittenEndsStayAndTheOthersKeepClear(string first, string second, string third)
    {
        var model = Build($$"""
            [Position(40, 200)] class Catalog { {{first}} Dictionary<string, Product> A; {{second}} Dictionary<int, Product> B; {{third}} Dictionary<long, Product> C; }
            [Position(500, 200)] class Product { int X; int Y; int Z; }
            """);

        AssertClear(model);
        foreach (var (written, edge) in new[] { first, second, third }.Zip(model.Edges.OrderBy(e => e.Member, StringComparer.Ordinal)))
        {
            Assert.Equal(written.Length > 0, edge.From.Fixed);
            Assert.True(written.Length == 0 || written.Contains(FormattableString.Invariant($"{edge.From.Position})"), StringComparison.Ordinal));
        }
    }

    [Fact]
    public void EndsWrittenOnOnePointGetRoomToMoveApart()
    {
        var model = Build("""
            [Position(40, 200)] class Catalog { [From(Side.Right, 0.5)] Dictionary<string, Product> A; [From(Side.Right, 0.5)] Dictionary<int, Product> B; }
            [Position(500, 200)] class Product {}
            """);
        var height = Box(model, "Catalog").Bounds.Height;

        Assert.Equal(Math.Ceiling(model.Edges.Sum(e => e.Qualifier!.Bounds.Height) + (3 * SideFit.Gap)), height);
    }

    [Fact]
    public void OtherLinesOnTheSideKeepClearOfTheQualifiers()
    {
        var model = Build("""
            [Position(40, 200)] class Catalog { Dictionary<string, Product> A; Product Best; Dictionary<int, Product> B; Product Worst; }
            [Position(500, 200)] class Product { int X; int Y; int Z; int U; int V; }
            """);

        AssertClear(model);
        foreach (var plain in model.Edges.Where(e => e.Qualifier is null))
        {
            Assert.All(model.Edges.Where(e => e.Qualifier is not null), q => Assert.False(
                plain.Points[0].Y > q.Qualifier!.Bounds.Y && plain.Points[0].Y < q.Qualifier.Bounds.Y + q.Qualifier.Bounds.Height, $"{plain.Id} under {q.Id}"));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("Dictionary<string, Other> C; Dictionary<long, Other> D;")]
    [InlineData("[From(Side.Right, 0.5)] Dictionary<long, Other> C;")]
    public void LinesToTheTypeItselfToo(string others)
    {
        var model = Build($"[Position(40, 200)] class Node {{ Dictionary<string, Node> ByName; Dictionary<int, Node> ById; Dictionary<(int a, int b), Node> ByPlace; {others} }} [Position(500, 200)] class Other {{}}");

        AssertClear(model);
        Assert.All(model.Edges.Where(e => e.Source == e.Target), e => Assert.Equal(Side.Right, e.From.Side));
    }

    [Fact]
    public void ASingleLineToTheTypeItselfStaysInTheMiddle()
    {
        var edge = Assert.Single(Build("[Position(40, 200)] class Node { Dictionary<string, Node> ByName; }").Edges);

        Assert.Equal(new Anchor(Side.Right, 0.5, false), edge.From);
    }

    [Fact]
    public void ACollapsedBoxAndADrawnRouteToo()
    {
        var model = Build("""
            [Position(40, 200), Collapsed] class Catalog { int X; int Y; [From(Side.Right, 0.3), Draw(60, 200, 30)] Dictionary<string, Product> A; [From(Side.Right, 0.6)] Dictionary<int, Product> B; }
            [Position(500, 200)] class Product {}
            """);
        var drawn = model.Edges.Single(e => e.Routed > 0);

        AssertClear(model);
        Assert.Equal(200 + Math.Round(0.3 * Box(model, "Catalog").Bounds.Height, MidpointRounding.AwayFromZero), drawn.Points[0].Y);
        Assert.Equal((60, 200), (drawn.Points[1].X - drawn.Points[0].X, drawn.Points[2].Y - drawn.Points[1].Y));
    }

    /// <summary>Moving a segment writes the end where it is drawn: the box should not jump then.</summary>
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void WritingAnEndWhereItIsDrawnKeepsTheBox(int count)
    {
        string Body(int written, double at) => $"[Position(40, 200)] class Catalog {{ {string.Join(' ', Enumerable.Range(0, count).Select(i => $"{(i == written ? FormattableString.Invariant($"[From(Side.Right, {at})] ") : "")}Dictionary<{(i % 2 == 0 ? "string" : "(string a, int b)")}, P{i}> M{i};"))} }}\n"
            + string.Join('\n', Enumerable.Range(0, count).Select(i => $"[Position(500, {40 + (i * 120)})] class P{i} {{}}"));
        var before = Build(Body(-1, 0));
        var compared = 0;

        for (var i = 0; i < count; i++)
        {
            var from = before.Edges.Single(e => e.Target == $"S.P{i}").From;
            if (from.Side == Side.Right)
            {
                var after = Build(Body(i, from.Position));

                AssertClear(after);
                if (before.Edges.Select(e => e.From.Side).SequenceEqual(after.Edges.Select(e => e.From.Side)))
                {
                    Assert.InRange(Box(after, "Catalog").Bounds.Height - Box(before, "Catalog").Bounds.Height, -6, 6);
                    compared++;
                }
            }
        }

        Assert.True(compared > 0);
    }

    [Fact]
    public void AlsoNextToATemplateBox()
    {
        var model = Build("""
            [Position(40, 200)] class Catalog<T> where T : class { [From(Side.Top, 0.1)] Dictionary<string, Product> A; Dictionary<int, Product> B; Dictionary<long, Product> C; Dictionary<char, Product> D; Dictionary<byte, Product> E; Dictionary<short, Product> F; }
            [Position(40, -300)] class Product {}
            """, "[diagram: ShowTemplateBoxes]");
        var template = Box(model, "Catalog").Template!.Bounds;

        AssertClear(model);
        Assert.True(model.Edges.Count(e => e.From.Side == Side.Top) > 1);
        Assert.All(model.Edges, e => Assert.False(Overlap(template, e.Qualifier!.Bounds), e.Id));
    }

    [Theory]
    [InlineData("Dictionary<string, Product> A;")]
    [InlineData("[From(Side.Right, 0.2)] Dictionary<string, Product> A; [From(Side.Right, 0.8)] Dictionary<int, Product> B;")]
    [InlineData("Dictionary<string, Product> A; Dictionary<int, Product> B; Dictionary<long, Product> C;")]
    public void ABoxWithRoomStaysAsItIs(string members)
    {
        var model = Build($"[Position(40, 200), Size(140, 220)] class Catalog {{ {members} }} [Position(500, 200), Size(140, 220)] class Product {{}}");

        Assert.Equal((140, 220), (Box(model, "Catalog").Bounds.Width, Box(model, "Catalog").Bounds.Height));
        Assert.All(model.Edges.Where(e => !e.From.Fixed).GroupBy(e => e.From.Side), side => Assert.Equal(
            side.Select((_, i) => Math.Round((i + 1.0) / (side.Count() + 1), 3)), side.Select(e => e.From.Position).Order()));
    }

    /// <summary>Many shapes of diagrams, with and without positions, qualified and plain lines.</summary>
    [Theory]
    [InlineData(4, false)]
    [InlineData(8, false)]
    [InlineData(13, false)]
    [InlineData(4, true)]
    [InlineData(8, true)]
    [InlineData(13, true)]
    public void DenseDiagramsToo(int count, bool positioned)
    {
        for (var seed = 1; seed <= 12; seed++)
        {
            Dense(count, positioned, seed);
        }
    }

    private static void Dense(int count, bool positioned, int seed)
    {
        var model = Build(string.Join('\n', Enumerable.Range(0, count).Select(i =>
            $"{(positioned ? $"[Position({(i % 4 * 330) + (i * seed % 3 * 20)}, {i / 4 * 330})] " : "")}class C{i} {{ {string.Join(' ', Enumerable.Range(0, 1 + (i * seed % 5)).Select(k => $"{((i + k + seed) % 3) switch { 0 => "Dictionary<(string a, int b), C{0}>", 1 => "Dictionary<string, C{0}>", _ => "C{0}" }} M{k};".Replace("{0}", $"{(i + (k * seed) + 1) % count}", StringComparison.Ordinal)))} }}")));

        AssertClear(model);
        Assert.All(model.Boxes, a => Assert.All(model.Boxes.Where(b => b.Id != a.Id), b => Assert.False(Overlap(a.Bounds, b.Bounds))));
    }
}

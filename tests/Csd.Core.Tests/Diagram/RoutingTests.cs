using System.Globalization;
using System.Text;
using System.Text.Json;
using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

public class RoutingTests
{
    private const double Eps = 1e-6;

    private static DiagramResult Build(string body) =>
        DiagramBuilder.Build(CsdParser.Parse($"using Csd;\nusing System.Collections.Generic;\nnamespace S;\n{body}"), TextMetrics.Default);

    private static bool HitsInterior(Rect r, Point a, Point b)
    {
        if (Math.Abs(a.Y - b.Y) < Eps)
        {
            return a.Y > r.Y + Eps && a.Y < r.Y + r.Height - Eps && Math.Min(a.X, b.X) < r.X + r.Width - Eps && Math.Max(a.X, b.X) > r.X + Eps;
        }

        return a.X > r.X + Eps && a.X < r.X + r.Width - Eps && Math.Min(a.Y, b.Y) < r.Y + r.Height - Eps && Math.Max(a.Y, b.Y) > r.Y + Eps;
    }

    private static bool OnBorder(Point p, Rect r) =>
        (p.X >= r.X - Eps && p.X <= r.X + r.Width + Eps && (Math.Abs(p.Y - r.Y) < Eps || Math.Abs(p.Y - (r.Y + r.Height)) < Eps)) ||
        (p.Y >= r.Y - Eps && p.Y <= r.Y + r.Height + Eps && (Math.Abs(p.X - r.X) < Eps || Math.Abs(p.X - (r.X + r.Width)) < Eps));

    private static void AssertSound(DiagramModel model)
    {
        var boxes = model.Boxes.ToDictionary(b => b.Id, b => b.Bounds);
        foreach (var edge in model.Edges)
        {
            var pts = edge.Points;
            Assert.True(pts.Count >= 2, edge.Id);
            Assert.True(OnBorder(pts[0], boxes[edge.Source]), $"{edge.Id} starts at {pts[0]}");
            Assert.True(OnBorder(pts[^1], boxes[edge.Target]), $"{edge.Id} ends at {pts[^1]}");
            for (var i = Math.Max(0, edge.Routed - 1); i + 1 < pts.Count; i++)
            {
                Assert.True(Math.Abs(pts[i].X - pts[i + 1].X) < Eps || Math.Abs(pts[i].Y - pts[i + 1].Y) < Eps, $"{edge.Id}: diagonal segment {i}");
                foreach (var box in model.Boxes)
                {
                    Assert.False(HitsInterior(box.Bounds, pts[i], pts[i + 1]), $"{edge.Id}: segment {pts[i]}–{pts[i + 1]} crosses {box.Id}");
                }
            }
        }
    }

    /// <summary>Real corners (a kept Draw end on a straight run is not one).</summary>
    private static int Bends(Edge e) => Enumerable.Range(1, Math.Max(0, e.Points.Count - 2))
        .Count(i => !(Math.Abs(e.Points[i - 1].X - e.Points[i + 1].X) < Eps || Math.Abs(e.Points[i - 1].Y - e.Points[i + 1].Y) < Eps));

    // --- 4.7 Draw ------------------------------------------------------------------------------

    [Theory]
    [InlineData("Right", "40", "R40")]
    [InlineData("Left", "40", "L40")]
    [InlineData("Right", "40, -60, 30", "R40 U60 R30")]
    [InlineData("Top", "20, 760", "U20 R760")]
    [InlineData("Bottom", "30, -80, 20", "D30 L80 D20")]
    [InlineData("Right", "40, 30, -60", "R40 D30 L60")]
    public void DrawPathsGiveTheWrittenRoute(string side, string path, string expected)
    {
        var model = Build($"[Position(400, 300)] class T {{ [From(Side.{side}), Draw({path})] public L L {{ get; }} }} [Position(1400, 900)] class L {{}}").Model;
        var edge = model.Edges.Single();
        var numbers = path.Split(',').Select(int.Parse).ToArray();

        Assert.Equal(numbers.Length + 1, edge.Routed);
        Assert.Equal(numbers, edge.Route);
        var steps = new StringBuilder();
        for (var i = 0; i + 1 < edge.Routed; i++)
        {
            var (a, b) = (edge.Points[i], edge.Points[i + 1]);
            var (dx, dy) = (b.X - a.X, b.Y - a.Y);
            (dx, dy) = (Math.Round(dx, 3), Math.Round(dy, 3));
            steps.Append(dx > 0 ? $" R{dx}" : dx < 0 ? $" L{-dx}" : dy > 0 ? $" D{dy}" : $" U{-dy}");
        }

        Assert.Equal(expected, steps.ToString().Trim());
        Assert.Equal((Side)Enum.Parse(typeof(Side), side), edge.From.Side);
        Assert.True(edge.From.Fixed);
        AssertSound(model);
    }

    [Fact]
    public void DrawEndIsKeptEvenWhenTheRouteGoesStraightOn()
    {
        var model = Build("[Position(100, 100)] class T { [From(Side.Right), Draw(40)] public L L { get; } } [Position(500, 100)] class L {}").Model;
        var edge = model.Edges.Single();

        var box = model.Boxes[0].Bounds;
        Assert.Equal(new Point(box.X + box.Width + 40, box.Y + (box.Height / 2)), edge.Points[edge.Routed - 1]);
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(6)]
    public void DrawEndingInsideTheTargetIsCutBackToItsSide(double overshoot)
    {
        const string Boxes = "[Position(100, 100)] class T { [From(Side.Right), To(Side.Left), Draw(LEN)] public L L { get; } } [Position(500, 100)] class L {}";
        var plain = Build(Boxes.Replace("Draw(LEN)", "Draw(1)", StringComparison.Ordinal)).Model;
        var (source, target) = (plain.Boxes[0].Bounds, plain.Boxes[1].Bounds);
        var length = (int)Math.Ceiling(target.X - (source.X + source.Width) + overshoot);
        var model = Build(Boxes.Replace("LEN", length.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)).Model;
        var edge = model.Edges.Single();
        var tip = edge.Points[0].X + length;
        Assert.InRange(tip - target.X, overshoot, overshoot + 1);

        Assert.Equal(2, edge.Points.Count);
        Assert.Equal(2, edge.Routed);
        Assert.Equal(new Point(target.X, edge.Points[0].Y), edge.Points[^1]);
        Assert.Equal(Side.Left, edge.To.Side);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void DrawNearTheTargetSideBesideItsAnchorGoesStraightIn(int gap)
    {
        // T-0066: the Draw meets the side away from the fixed To; routing to the stub would form a hook.
        const string Boxes = "[Position(100, 300)] class T { [From(Side.Top, 0.5), To(Side.Bottom, 0.7), Draw(LEN)] public L L { get; } } [Position(100, 100)] class L {}";
        var plain = Build(Boxes.Replace("Draw(LEN)", "Draw(1)", StringComparison.Ordinal)).Model;
        var (source, target) = (plain.Boxes[0].Bounds, plain.Boxes[1].Bounds);
        var length = (int)Math.Floor(source.Y - (target.Y + target.Height)) - gap;

        var edge = Build(Boxes.Replace("LEN", length.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)).Model.Edges.Single();

        Assert.Equal(gap == 0 ? 2 : 3, edge.Points.Count);
        Assert.Equal(edge.Points[0].X, edge.Points[^1].X, 3);
        Assert.Equal(target.Y + target.Height, edge.Points[^1].Y, 3);
        Assert.InRange(edge.Points[^1].X, target.X, target.X + target.Width);
        Assert.True(Math.Abs(edge.Points[^1].X - (target.X + (target.Width * 0.7))) > 1);
    }

    [Fact]
    public void DrawWithoutFromIsRoutedAutomatically()
    {
        var result = Build("[Position(100, 100)] class T { [Draw(40)] public L L { get; } } [Position(500, 100)] class L {}");

        Assert.Equal(0, result.Model.Edges.Single().Routed);
        Assert.Contains(result.Diagnostics, d => d.Code == "CSD0100");
    }

    // --- Anchors -------------------------------------------------------------------------------

    [Fact]
    public void FixedAnchorsAreKept()
    {
        var model = Build("[Position(100, 100)] class T { [From(Side.Bottom, 0.25), To(Side.Left, 0.8)] public L L { get; } } [Position(500, 100)] class L {}").Model;
        var edge = model.Edges.Single();
        var (t, l) = (model.Boxes[0].Bounds, model.Boxes[1].Bounds);

        Assert.Equal(new Anchor(Side.Bottom, 0.25, true), edge.From);
        Assert.Equal(new Anchor(Side.Left, 0.8, true), edge.To);
        // Anchor points are whole units (csd-syntax 4.6, B-0001).
        Assert.Equal(new Point(Math.Round(t.X + (t.Width * 0.25), MidpointRounding.AwayFromZero), t.Y + t.Height), edge.Points[0]);
        Assert.Equal(new Point(l.X, Math.Round(l.Y + (l.Height * 0.8), MidpointRounding.AwayFromZero)), edge.Points[^1]);
        AssertSound(model);
    }

    [Fact]
    public void FreeAnchorsSharingASideAreSpread()
    {
        var model = Build("""
            [Position(100, 100)] class T { public A A { get; } public B B { get; } public C C { get; } }
            [Position(500, 0)] class A {}
            [Position(500, 150)] class B {}
            [Position(500, 300)] class C {}
            """).Model;

        var starts = model.Edges.Select(e => e.From).ToList();
        Assert.All(starts, a => Assert.False(a.Fixed));
        Assert.Equal(3, starts.Select(a => (a.Side, a.Position)).Distinct().Count());
        AssertSound(model);
    }

    [Fact]
    public void HierarchyUsesTreeStyleWhenTheBaseIsAbove()
    {
        var model = Build("[Position(300, 40)] interface IBase {} [Position(100, 300)] class A : IBase {} [Position(500, 300)] class B : IBase {}").Model;

        Assert.All(model.Edges, e => Assert.Equal((Side.Top, Side.Bottom), (e.From.Side, e.To.Side)));
        Assert.Single(model.Edges.Select(e => e.Points[^1]).Distinct());
    }

    [Fact]
    public void SelfAssociationUsesTwoSides()
    {
        var model = Build("[Position(100, 100)] class Node { public Node? Next { get; } }").Model;
        var edge = model.Edges.Single();

        Assert.NotEqual(edge.From.Side, edge.To.Side);
        AssertSound(model);
    }

    [Fact]
    public void SelfAssociationDefaultsAreNotFixed()
    {
        var edge = Build("[Position(100, 100)] class Node { public Node? Next { get; } }").Model.Edges.Single();

        Assert.False(edge.From.Fixed);
        Assert.False(edge.To.Fixed);
    }

    [Fact]
    public void CloseNeighboursStayObstacles()
    {
        AssertSound(Build("[Position(100, 100)] class A { public C C { get; } } [Position(130, 90)] class B {} [Position(600, 100)] class C {}").Model);
    }

    [Fact]
    public void WideObstaclesDoNotHideOthersFromTheWindow()
    {
        var wide = string.Concat(Enumerable.Repeat("int a", 1)) + new string('x', 480);
        AssertSound(Build($"[Position(100, 100)] class A {{ public C C {{ get; }} }} [Position(100, 400)] class C {{}} [Position(-2000, 250)] class W {{ int {wide}; }} [Position(800, 90)] class O2 {{}}").Model);
    }

    [Fact]
    public void EnclosedBoxNeverRoutesThroughItself()
    {
        var model = Build("""
            [Position(300, 300)] class X { public Far F { get; } }
            [Position(250, 230), Size(200, 60)] class N1 {}
            [Position(250, 340), Size(200, 60)] class S1 {}
            [Position(230, 230), Size(15, 170)] class W1 {}
            [Position(380, 230), Size(15, 170)] class E1 {}
            [Position(900, 900)] class Far {}
            """).Model;
        var edge = model.Edges.Single();
        var x = model.Boxes.Single(b => b.Id == "S.X").Bounds;

        Assert.All(edge.Points.Zip(edge.Points.Skip(1)), s => Assert.False(HitsInterior(x, s.First, s.Second), $"{s} crosses X"));
    }

    // --- Properties ----------------------------------------------------------------------------

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9, 140, 120)]
    [InlineData(10, 140, 120)]
    [InlineData(11, 140, 120)]
    [InlineData(12, 140, 120)]
    public void RandomLayoutsNeverCrossABox(int seed, int dx = 260, int dy = 220)
    {
        var random = new Random(seed);
        var sb = new StringBuilder();
        const int n = 12;
        for (var i = 0; i < n; i++)
        {
            var refs = string.Concat(Enumerable.Range(0, random.Next(0, 3)).Select(_ => random.Next(n)).Distinct().Where(j => j != i).Select(j => $" public T{j} M{j} {{ get; }}"));
            var baseType = i > 0 && random.Next(3) == 0 ? $" : T{random.Next(i)}" : "";
            sb.AppendLine($"[Position({(i % 4 * dx) + random.Next(0, 80)}, {(i / 4 * dy) + random.Next(0, 80)})] class T{i}{baseType} {{{refs} }}");
        }

        var first = Build(sb.ToString()).Model;
        AssertSound(first);
        Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(Build(sb.ToString()).Model));
    }

    [Fact]
    public void AbstractFactoryRoutesCleanly()
    {
        var model = DiagramBuilder.Build(CsdParser.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.csd"))), TextMetrics.Default).Model;

        AssertSound(model);
        Assert.Equal(model.Edges.Count, model.Edges.Count(e => e.Points.Count >= 2));
        var bends = model.Edges.Sum(Bends);
        Assert.True(bends <= 23, $"{bends} bends; the hand-drawn reference has 18 (limit +30 %)");
    }
}

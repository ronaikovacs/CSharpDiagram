using System.Globalization;
using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Editing.Internal;
using Csd.Core.Model;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

public class RerouteEditTests
{
    private const string Head = "using Csd;\nnamespace S;\n";
    private const string Id = "association:S.T::L";

    private static DiagramResult Render(string text) => DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default);

    private static Edge EdgeOf(string text) => Render(text).Model.Edges.Single(e => e.Id == Id);

    private static Rect BoundsOf(string text, string id) => Render(text).Model.Boxes.Single(b => b.Id == id).Bounds;

    // --- Canonical form (csd-syntax 4.7 table) ---------------------------------------------------

    [Theory]
    [InlineData(new[] { 40, 2, 30 }, new[] { 70 })] // tiny jog → zero → merged
    [InlineData(new[] { 40, 0, 30 }, new[] { 70 })] // zero segment, straight on
    [InlineData(new[] { 40, 0, -10 }, new[] { 30 })] // zero segment, back on the same line
    [InlineData(new[] { 40, 0, -35 }, new[] { 10 })] // minimum stub
    [InlineData(new[] { 40, 0, -50 }, new[] { 10 })] // minimum stub, negative
    [InlineData(new[] { 40, -60, 0 }, new[] { 40, -60 })] // zero at the end is dropped
    [InlineData(new[] { 40, -60, 30 }, new[] { 40, -60, 30 })] // already canonical
    [InlineData(new[] { 40, 3, 0, -3, 20 }, new[] { 60 })] // repeated until no zero is left
    public void CanonicalRules(int[] path, int[] expected)
    {
        Assert.Equal(expected, RouteCanonicalizer.Canonical([.. path], Settings));
    }

    [Fact]
    public void PathFromPointsFollowsTheSideAndScreenAxes()
    {
        Assert.Equal([40, -60, 30], RouteCanonicalizer.Path([new(100, 50), new(140, 50), new(140, -10), new(170, -10)], Side.Right, Settings));
        Assert.Equal([20, 760], RouteCanonicalizer.Path([new(50, 0), new(50, -20), new(810, -20)], Side.Top, Settings));
        Assert.Equal([30, -80, 20], RouteCanonicalizer.Path([new(50, 100), new(50, 130), new(-30, 130), new(-30, 150)], Side.Bottom, Settings));
        Assert.Equal([40], RouteCanonicalizer.Path([new(0, 50), new(-40, 50)], Side.Left, Settings));
    }

    [Fact]
    public void PointsOnOneLineAndTinyJogsMerge()
    {
        Assert.Equal([70], RouteCanonicalizer.Path([new(100, 50), new(140, 50), new(140, 52), new(170, 52)], Side.Right, Settings));
        Assert.Equal([70], RouteCanonicalizer.Path([new(100, 50), new(140, 50), new(170, 50)], Side.Right, Settings));
    }

    [Fact]
    public void GridSnapsBendsAndNumbersAreWhole()
    {
        // B-0001: the end stays where it is (whole units) and a bend in line with it keeps its line; other bends snap to the grid.
        Assert.Equal([40, -50, 31, -30], RouteCanonicalizer.Path([new(100, 50), new(137, 50), new(137, -9), new(171, -9), new(171, -30)], Side.Right, Settings with { Grid = 20 }));
        Assert.Equal([40, -59, 31], RouteCanonicalizer.Path([new(100, 50), new(137, 50), new(137, -9), new(171, -9)], Side.Right, Settings with { Grid = 20 }));
        Assert.Equal([40, -60], RouteCanonicalizer.Path([new(100, 50), new(140.4, 50), new(140.4, -9.6)], Side.Right, Settings));
    }

    [Fact]
    public void AnchorIsTheNearestSide()
    {
        var box = new Rect(0, 0, 100, 50);

        Assert.Equal((Side.Right, 0.25), RouteCanonicalizer.Anchor(box, new Point(100, 12.5)));
        Assert.Equal((Side.Top, 0.5), RouteCanonicalizer.Anchor(box, new Point(50, 0)));
        Assert.Equal((Side.Bottom, 1d), RouteCanonicalizer.Anchor(box, new Point(130, 51)));
    }

    // --- rerouteEdge -----------------------------------------------------------------------------

    private const string TwoBoxes = Head + "[Position(0, 0)] class T { public L L { get; } } [Position(400, 0)] class L { }";

    [Fact]
    public void ReroutingThroughADetourWritesFromAndDrawAndReRendersTheDrawnPart()
    {
        var t = BoundsOf(TwoBoxes, "S.T");
        var l = BoundsOf(TwoBoxes, "S.L");
        var start = new Point(t.X + t.Width, t.Y + (t.Height / 2));
        var drawn = new List<Point> { start, new(start.X + 40, start.Y), new(start.X + 40, start.Y + 200), new(l.X + (l.Width / 2), start.Y + 200), new(l.X + (l.Width / 2), l.Y + l.Height) };

        var result = Apply(TwoBoxes, new RerouteEdgeEdit(Id, drawn));

        Assert.Contains("From(Side.Right)", result, StringComparison.Ordinal);
        Assert.Contains("Draw(40, 200", result, StringComparison.Ordinal);
        var route = EdgeOf(result).Points;
        Assert.Equal(start, route[0]);
        Assert.Equal(new Point(start.X + 40, start.Y + 200), route[2]);
    }

    [Fact]
    public void DrawingTheAutomaticRouteKeepsOnlyFrom()
    {
        var text = Head + "[Position(0, 0)] class T { [From(Side.Right)] public L L { get; } } [Position(400, 0)] class L { }";
        var route = EdgeOf(text).Points;

        var result = Apply(text, new RerouteEdgeEdit(Id, route));

        Assert.Equal(text, result);
        Assert.DoesNotContain("Draw", result, StringComparison.Ordinal);
    }

    [Fact]
    public void ReroutingAnAutomaticEdgeWithItsOwnRouteAddsFromOnly()
    {
        var route = EdgeOf(TwoBoxes).Points;

        var result = Apply(TwoBoxes, new RerouteEdgeEdit(Id, route));

        Assert.DoesNotContain("Draw", result, StringComparison.Ordinal);
        Assert.DoesNotContain("To(", result, StringComparison.Ordinal);
        Assert.Equal(route, EdgeOf(result).Points);
    }

    [Fact]
    public void ToIsWrittenWhenTheDrawnEndDiffersFromTheRouter()
    {
        var t = BoundsOf(TwoBoxes, "S.T");
        var l = BoundsOf(TwoBoxes, "S.L");
        var start = new Point(t.X + t.Width, t.Y + (t.Height / 2));
        var bottom = new Point(l.X + (l.Width * 0.25), l.Y + l.Height);
        var drawn = new List<Point> { start, new(start.X + 40, start.Y), new(start.X + 40, bottom.Y + 60), new(bottom.X, bottom.Y + 60), bottom };

        var result = Apply(TwoBoxes, new RerouteEdgeEdit(Id, drawn));

        Assert.Contains("To(Side.Bottom, 0.25)", result, StringComparison.Ordinal);
        var end = EdgeOf(result).Points[^1];
        // Anchor points are whole units (B-0001).
        Assert.Equal(new Point(Math.Round(bottom.X, MidpointRounding.AwayFromZero), bottom.Y), end);
    }

    [Fact]
    public void TypeLevelEdgesUseTheTargetForm()
    {
        var text = Head + "[Position(0, 200)] interface IA { }\n[Position(0, 0)]\nclass T : IA { }";
        var t = BoundsOf(text, "S.T");
        var a = BoundsOf(text, "S.IA");
        var start = new Point(t.X + t.Width, t.Y + (t.Height / 2));
        var drawn = new List<Point> { start, new(start.X + 60, start.Y), new(start.X + 60, a.Y + (a.Height / 2)), new(a.X + a.Width, a.Y + (a.Height / 2)) };

        var result = Apply(text, new RerouteEdgeEdit("realization:S.T->IA", drawn));

        Assert.Contains("From<IA>(Side.Right)", result, StringComparison.Ordinal);
        Assert.Contains("Draw<IA>(60", result, StringComparison.Ordinal);
    }

    // Boxes 100 x 60: T at (0, 0), L at (300, 0).
    private const string Sized = Head + "[Position(0, 0), Size(100, 60)] class T { public L L { get; } } [Position(300, 0), Size(100, 60)] class L { }";

    private static bool Passes(IReadOnlyList<Point> route, Point p) => route.Any(q => Math.Abs(q.X - p.X) < 1 && Math.Abs(q.Y - p.Y) < 1);

    [Fact]
    public void ATinyJogOnTheAutomaticRouteKeepsOnlyFrom()
    {
        var result = Apply(Sized, new RerouteEdgeEdit(Id, [new(100, 30), new(200, 30), new(200, 32), new(300, 32)]));

        Assert.Equal(Sized.Replace("public L L", "[From(Side.Right)] public L L", StringComparison.Ordinal), result);
        Assert.DoesNotContain("Draw", result, StringComparison.Ordinal);
        Assert.DoesNotContain("To(", result, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTailTheRouterDrawsItselfIsLeftOut()
    {
        var drawn = new List<Point> { new(100, 30), new(150, 30), new(150, 120), new(250, 120), new(250, 122), new(350, 122), new(350, 60) };

        var result = Apply(Sized, new RerouteEdgeEdit(Id, drawn));

        Assert.Contains("Draw(50, 90", result, StringComparison.Ordinal);
        Assert.DoesNotContain("-62", result, StringComparison.Ordinal);
        var route = EdgeOf(result).Points;
        Assert.True(Passes(route, new Point(150, 120)) && Passes(route, new Point(350, 120)), string.Join(" ", route));
    }

    [Fact]
    public void AShortFirstSegmentGetsTheMinimumStubWithoutTo()
    {
        var drawn = new List<Point> { new(100, 30), new(104, 30), new(104, 120), new(250, 120), new(250, 30), new(300, 30) };

        var result = Apply(Sized, new RerouteEdgeEdit(Id, drawn));

        Assert.Contains("Draw(10, 90", result, StringComparison.Ordinal);
        Assert.DoesNotContain("To(", result, StringComparison.Ordinal);
    }

    [Fact]
    public void ACornerStartLeavesTheSideOfTheFirstSegment()
    {
        var drawn = new List<Point> { new(100, 0), new(150, 0), new(150, -50), new(350, -50), new(350, 0) };

        var result = Apply(Sized, new RerouteEdgeEdit(Id, drawn));

        Assert.Contains("From(Side.Right, 0)", result, StringComparison.Ordinal);
        var route = EdgeOf(result).Points;
        Assert.True(Passes(route, new Point(150, -50)) && Passes(route, new Point(350, -50)), string.Join(" ", route));
    }

    [Fact]
    public void DiagonalSegmentsAreInvalid()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(TwoBoxes, new RerouteEdgeEdit(Id, [new(100, 10), new(200, 80)])).Code);
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(TwoBoxes, new RerouteEdgeEdit(Id, [new(100, 10)])).Code);
    }

    // --- Ends near the target (T-0059) -----------------------------------------------------------

    private const string Offset = Head + "[Position(0, 0)] class T { public L L { get; } } [Position(400, 100)] class L { }";

    private const string Stacked = Head + "[Position(100, 0)] class T { [From(Side.Top)] public L L { get; } } [Position(100, 200)] class L { }";

    /// <summary>T-0156: what the canvas sends when an end segment is dragged past its box comes back as the same line.</summary>
    [Theory]
    [InlineData("50,60 50,90 200,90 200,30 300,30", "From(Side.Bottom)")] // first segment, below
    [InlineData("50,0 50,-30 200,-30 200,30 300,30", "From(Side.Top)")] // first segment, above
    [InlineData("100,30 200,30 200,90 350,90 350,60", "From(Side.Right)")] // last segment, below; the router ends there by itself, so no To (D-40)
    [InlineData("100,30 200,30 200,-30 350,-30 350,0", "From(Side.Right)")] // last segment, above
    [InlineData("100,30 200,30 200,80 350,80 350,60", "From(Side.Right)")] // last segment, below, nearest allowed
    [InlineData("50,60 50,90 350,90 350,60", "From(Side.Bottom)")] // one segment, below both boxes
    [InlineData("50,0 50,-20 350,-20 350,0", "From(Side.Top)")] // one segment, above both, nearest allowed
    public void AnEndSegmentDraggedPastItsBoxKeepsTheDrawnLine(string line, string expected)
    {
        var drawn = line.Split(' ').Select(p => p.Split(',')).Select(p => new Point(int.Parse(p[0], CultureInfo.InvariantCulture), int.Parse(p[1], CultureInfo.InvariantCulture))).ToList();

        var result = Apply(Sized, new RerouteEdgeEdit(Id, drawn));

        Assert.Contains(expected, result, StringComparison.Ordinal);
        Assert.Equal(drawn, EdgeOf(result).Points);
    }

    /// <summary>T-0156: the canvas shows a line that reaches the target box as the engine clips it (`clipToBoxes`).</summary>
    [Fact]
    public void AnEndSegmentDraggedIntoTheOtherBoxEndsWhereItEntersIt()
    {
        var (source, target) = (new Rect(0, 0, 100, 60), new Rect(300, 100, 100, 60));

        Assert.Equal([new(50, 60), new(50, 130), new(300, 130)], RouteCanonicalizer.ClipToBoxes([new(50, 60), new(50, 130), new(350, 130), new(350, 100)], source, target));
    }

    [Fact]
    public void APathRunningBackThroughItsSourceStartsWhereItLeavesIt()
    {
        var t = BoundsOf(Stacked, "S.T");
        var l = BoundsOf(Stacked, "S.L");
        var x = t.X + (t.Width / 2);

        // Up out of the top, a tiny step, then straight down through T to L: the user collapsed a loop (D-92).
        var drawn = new List<Point> { new(x, t.Y), new(x, t.Y - 40), new(x + 3, t.Y - 40), new(x + 3, l.Y) };
        var text = Apply(Stacked, new RerouteEdgeEdit(Id, drawn));
        var points = EdgeOf(text).Points;

        Assert.Contains("From(Side.Bottom", text, StringComparison.Ordinal);
        Assert.Equal(t.Y + t.Height, points[0].Y, 3);
        Assert.Equal(l.Y, points[^1].Y, 3);
        Assert.Equal(2, points.Count);
    }

    [Fact]
    public void APathEnteringItsTargetEarlyEndsWhereItEntersIt()
    {
        var t = BoundsOf(Stacked, "S.T");
        var l = BoundsOf(Stacked, "S.L");
        var x = Math.Round(t.X + (t.Width / 2), MidpointRounding.AwayFromZero);
        var below = l.Y + l.Height + 30;

        // From T's bottom down through L, round and back into L's right side: it ends on L's top (D-92).
        var drawn = new List<Point> { new(x, t.Y + t.Height), new(x, below), new(l.X + l.Width + 20, below), new(l.X + l.Width + 20, l.Y + (l.Height / 2)), new(l.X + l.Width, l.Y + (l.Height / 2)) };
        var points = EdgeOf(Apply(Stacked, new RerouteEdgeEdit(Id, drawn))).Points;

        Assert.Equal(new Point(x, t.Y + t.Height), points[0]);
        Assert.Equal(l.Y, points[^1].Y, 3);
        Assert.Equal(x, points[^1].X, 3);
    }

    [Fact]
    public void ClippingLeavesAnOrdinaryPathAlone()
    {
        var drawn = new List<Point> { new(50, 0), new(50, -20), new(200, -20), new(200, 100) };

        Assert.Equal(drawn, RouteCanonicalizer.ClipToBoxes(drawn, new Rect(0, 0, 100, 50), new Rect(150, 100, 100, 50)));
    }

    [Fact]
    public void AShortLastSegmentEndsStraightInsteadOfAHook()
    {
        var t = BoundsOf(Offset, "S.T");
        var l = BoundsOf(Offset, "S.L");
        var s = new Point(t.X + t.Width, t.Y + (t.Height / 2));
        var y = l.Y + (l.Height / 2);
        var drawn = new List<Point> { s, new(300, s.Y), new(300, y - 8), new(390, y - 8), new(390, y), new(l.X, y) };

        var text = Apply(Offset, new RerouteEdgeEdit(Id, drawn));
        var points = EdgeOf(text).Points;

        Assert.Contains("Draw(277, 92, 90, 8)]", text, StringComparison.Ordinal);
        Assert.Equal(6, points.Count);
        Assert.Equal(new Point(l.X, y), points[^1]);
        Assert.Equal(390, points[^2].X);
    }

    [Fact]
    public void AnEndInLineWithARoundedAnchorHasNoTinyJog()
    {
        var t = BoundsOf(Offset, "S.T");
        var l = BoundsOf(Offset, "S.L");
        var s = new Point(t.X + t.Width, t.Y + (t.Height / 2));
        var drawn = new List<Point> { s, new(300, s.Y), new(300, l.Y + 4), new(l.X, l.Y + 4) };

        var text = Apply(Offset, new RerouteEdgeEdit(Id, drawn));
        var points = EdgeOf(text).Points;

        Assert.Contains("To(Side.Left, 0.167)", text, StringComparison.Ordinal);
        Assert.Equal(4, points.Count);
        Assert.Equal(points[^2].Y, points[^1].Y);
    }

    [Fact]
    public void ADrawEndingOnTheTargetBorderHasNoRepeatedEnd()
    {
        var text = Head + "[Position(0, 0)] class T { [From(Side.Bottom), Draw(76)] public L L { get; } } [Position(0, 100)] class L { }";

        var points = EdgeOf(text).Points;

        Assert.Equal(2, points.Count);
        Assert.Equal(100, points[^1].Y);
    }

    [Fact]
    public void AStraightEndNeverLeavesTheTargetSide()
    {
        var text = Head + "[Position(0, 0)] class T { [From(Side.Right, 0), Draw(150), To(Side.Left, 0)] public L L { get; } } [Position(400, 1)] class L { }";
        var l = BoundsOf(text, "S.L");

        var end = EdgeOf(text).Points[^1];

        Assert.Equal(l.X, end.X);
        Assert.InRange(end.Y, l.Y, l.Y + l.Height);
    }

    // --- B-0001: routes that share a line keep exactly the same coordinates ----------------------

    private const string Shared = Head + "[Position(300, 0)] interface IShape { } [Position(0, 200)] class Al : IShape { } [Position(500, 200)] class Bravissimo : IShape { }";

    [Theory]
    [InlineData(null)]
    [InlineData(20.0)]
    public void TwoDrawnRoutesIntoOneArrowheadShareTheirTrunk(double? grid)
    {
        var settings = Settings with { Grid = grid };
        var text = Shared;
        var target = BoundsOf(text, "S.IShape");
        var trunk = target.X + (target.Width / 2);

        // Both routes leave their box's top, meet on one horizontal line and run up one trunk into the interface.
        foreach (var source in new[] { "S.Al", "S.Bravissimo" })
        {
            var box = BoundsOf(text, source);
            var x = box.X + (box.Width / 2);
            var drawn = new List<Point> { new(x, box.Y), new(x, 120), new(trunk, 120), new(trunk, target.Y + target.Height) };
            text = Apply(text, new RerouteEdgeEdit($"realization:{source}->IShape", drawn), settings);
        }

        var edges = Render(text).Model.Edges;
        var a = edges.Single(e => e.Source == "S.Al").Points;
        var b = edges.Single(e => e.Source == "S.Bravissimo").Points;

        // After each route's own corner on the shared horizontal line, both run on exactly the same points, in whole units.
        static List<Point> SharedPart(IReadOnlyList<Point> points) => [.. points.SkipWhile(p => p.Y > 120).Skip(1)];
        Assert.NotEmpty(SharedPart(a));
        Assert.Equal(SharedPart(a), SharedPart(b));
        Assert.All(a.Concat(b), p => Assert.True(p.X == Math.Round(p.X) && p.Y == Math.Round(p.Y), $"{p} is not in whole units"));
    }
}

using Csd.Core.Contracts;
using Csd.Core.Export.Internal;

namespace Csd.Core.Tests.Export;

/// <summary>T-0105: the export draws the shared part of lines once, as the canvas does (sharedLines.test.ts has the same cases).</summary>
public sealed class SharedLinesTests
{
    private static (IReadOnlyList<Point> Points, bool Dashed) Line(bool dashed, params (double X, double Y)[] points) =>
        ([.. points.Select(p => new Point(p.X, p.Y))], dashed);

    [Fact]
    public void A_line_that_shares_nothing_is_kept_as_it_is()
    {
        var a = Line(true, (0, 0), (0, 50), (80, 50));
        var parts = SharedLines.VisibleParts([a])[0];
        Assert.True(SharedLines.IsWhole(a.Points, parts));
    }

    [Fact]
    public void Two_dashed_lines_on_one_trunk_draw_it_once()
    {
        var a = Line(true, (100, 200), (100, 0));
        var b = Line(true, (200, 150), (100, 150), (100, 0));
        var parts = SharedLines.VisibleParts([a, b]);
        Assert.True(SharedLines.IsWhole(a.Points, parts[0]));
        Assert.Equal([new Point(200, 150), new Point(100, 150)], Assert.Single(parts[1]));
    }

    [Fact]
    public void A_segment_overlapped_in_the_middle_is_split_and_keeps_its_direction()
    {
        var a = Line(false, (40, 10), (60, 10));
        var b = Line(false, (100, 10), (0, 10));
        var parts = SharedLines.VisibleParts([a, b])[1];
        Assert.Equal(2, parts.Count);
        Assert.Equal([new Point(100, 10), new Point(60, 10)], parts[0]);
        Assert.Equal([new Point(40, 10), new Point(0, 10)], parts[1]);
    }

    [Fact]
    public void A_solid_and_a_dashed_line_on_the_same_path_are_not_merged()
    {
        var a = Line(false, (0, 0), (100, 0));
        var b = Line(true, (0, 0), (100, 0));
        Assert.True(SharedLines.IsWhole(b.Points, SharedLines.VisibleParts([a, b])[1]));
    }

    [Fact]
    public void A_line_wholly_covered_draws_nothing()
    {
        var a = Line(true, (0, 0), (100, 0));
        var b = Line(true, (20, 0), (80, 0));
        Assert.Empty(SharedLines.VisibleParts([a, b])[1]);
    }

    [Fact]
    public void Points_closer_than_the_tolerance_count_as_one()
    {
        var a = Line(false, (10, 0), (10, 1e-9), (10, 50));
        Assert.True(SharedLines.IsWhole(a.Points, SharedLines.VisibleParts([a])[0]));
    }

    [Fact]
    public void End_markers_get_the_nearest_segment_with_a_length()
    {
        var points = Line(false, (0, 0), (0, 0), (0, 40), (30, 40), (30, 40)).Points;
        Assert.Equal([new Point(0, 0), new Point(0, 40)], SharedLines.EndSegment(points, atEnd: false)!);
        Assert.Equal([new Point(0, 40), new Point(30, 40)], SharedLines.EndSegment(points, atEnd: true)!);
        Assert.Null(SharedLines.EndSegment([new Point(1, 1)], atEnd: true));
    }
}

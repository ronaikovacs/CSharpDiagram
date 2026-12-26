namespace Csd.Core.Diagram.Internal;

/// <summary>A line end on one side of a box.</summary>
/// <param name="Extent">How much of the side its qualifier box takes; 0 without one.</param>
/// <param name="At">Its position (0 to 1) if it can't be chosen here, otherwise null.</param>
internal sealed record SideEnd(double Extent, double? At);

/// <summary>
/// Places the line ends on a side that has qualifier boxes so that these do not overlap, and says how long the side must be
/// for that (csd-syntax 5.1, T-0168).
/// </summary>
internal static class SideFit
{
    /// <summary>Between two qualifier boxes, and between one and another line.</summary>
    public const double Gap = 4;

    private const double Rounding = 1;

    /// <summary>The position of each end along the side, in the order given; null if the free ones do not fit.</summary>
    /// <param name="ends">The ends in the order they should have along the side.</param>
    /// <param name="length">The length of the side.</param>
    /// <param name="usable">How much of it, from its start, the free ends may use.</param>
    public static double[]? Arrange(IReadOnlyList<SideEnd> ends, double length, double usable)
    {
        var free = Enumerable.Range(0, ends.Count).Where(i => ends[i].At is null).ToList();
        var result = ends.Select(e => (e.At ?? 0) * length).ToArray();
        for (var k = 0; k < free.Count; k++)
        {
            result[free[k]] = (k + 1.0) / (free.Count + 1) * usable;
        }

        // The usual even spread, if it is good enough.
        if (free.All(i => Inside(ends[i], result[i], usable) && Enumerable.Range(0, ends.Count).All(j => j == i || Clear(ends[i], result[i], ends[j], result[j]))))
        {
            return result;
        }

        return free.Count == ends.Count ? WithEqualGaps(ends, usable)
            : AroundFixed(ends, length, usable, Enumerable.Range(0, ends.Count)) ?? AroundFixed(ends, length, usable, LargestFirst(ends));
    }

    /// <summary>True if the ends, drawn at <paramref name="at"/> (0 to 1), are clear of each other and the qualifiers stay on the side.</summary>
    public static bool IsClear(IReadOnlyList<SideEnd> ends, IReadOnlyList<double> at, double length, double usable)
    {
        if (ends.Any(e => e.Extent > length))
        {
            return false;
        }

        for (var i = 0; i < ends.Count; i++)
        {
            // Anchors are rounded to whole units, so the gap may be a little smaller than asked for.
            if ((ends[i].At is null && !Inside(ends[i], at[i] * length, usable, Rounding / 2))
                || Enumerable.Range(0, i).Any(j => ends[i].Extent + ends[j].Extent > 0 && !Clear(ends[i], at[i] * length, ends[j], at[j] * length, Rounding)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The shortest length, at least <paramref name="length"/>, at which no qualifier boxes overlap, in whichever order the ends come.</summary>
    /// <remarks>
    /// Ends written close together would need a huge box. Beyond twice the room all ends need, the box only gets that room, so
    /// that they can be moved apart.
    /// </remarks>
    public static double Needed(IReadOnlyList<SideEnd> ends, double length, Func<double, double> usable)
    {
        if (ends.All(e => e.Extent == 0))
        {
            return length;
        }

        var room = Math.Ceiling(ends.Sum(e => e.Extent) + ((ends.Count + 1) * Gap));
        var shortest = Math.Max(length, Math.Ceiling(ends.Max(e => e.Extent) + (2 * Gap)));
        var limit = Math.Max(usable(shortest), 2 * room);
        var step = Math.Max(1, Math.Floor(room / 100)); // many ends: not every unit is worth trying
        for (var l = shortest; usable(l) <= limit; l += step)
        {
            if (FixedClear(ends, l) && Fits(ends, l, usable(l)))
            {
                return l;
            }
        }

        var longer = Math.Max(shortest, room);
        while (usable(longer) < limit && !Fits(ends, longer, usable(longer)))
        {
            longer += step;
        }

        return longer;
    }

    private static bool Fits(IReadOnlyList<SideEnd> ends, double length, double usable) =>
        (ends.All(e => e.At is null) ? WithEqualGaps(ends, usable) : AroundFixed(ends, length, usable, LargestFirst(ends))) is not null;

    private static IEnumerable<int> LargestFirst(IReadOnlyList<SideEnd> ends) =>
        Enumerable.Range(0, ends.Count).OrderByDescending(i => ends[i].Extent).ThenBy(i => ends[i].At ?? 0);

    private static double[]? WithEqualGaps(IReadOnlyList<SideEnd> ends, double usable)
    {
        var gap = (usable - ends.Sum(e => e.Extent)) / (ends.Count + 1);
        if (gap < Gap)
        {
            return null;
        }

        var result = new double[ends.Count];
        var at = 0.0;
        for (var i = 0; i < ends.Count; i++)
        {
            result[i] = at + gap + (ends[i].Extent / 2);
            at += gap + ends[i].Extent;
        }

        return result;
    }

    /// <summary>Each free end goes as near as possible to its share of the side, next to the ends that have their place.</summary>
    private static double[]? AroundFixed(IReadOnlyList<SideEnd> ends, double length, double usable, IEnumerable<int> order)
    {
        var result = ends.Select(e => (e.At ?? 0) * length).ToArray();
        var placed = Enumerable.Range(0, ends.Count).Where(i => ends[i].At is not null).ToList();
        foreach (var (i, rank) in order.Select((i, rank) => (i, rank)).Where(p => ends[p.i].At is null))
        {
            var wanted = (rank + 1.0) / (ends.Count + 1) * usable;
            var places = placed.SelectMany(j => new[] { result[j] - Distance(ends[i], ends[j]), result[j] + Distance(ends[i], ends[j]) })
                .Append(wanted)
                .Where(p => Inside(ends[i], p, usable) && placed.All(j => Clear(ends[i], p, ends[j], result[j])))
                .ToList();
            if (places.Count == 0)
            {
                return null;
            }

            result[i] = places.MinBy(p => Math.Abs(p - wanted));
            placed.Add(i);
        }

        return result;
    }

    private static bool FixedClear(IReadOnlyList<SideEnd> ends, double length)
    {
        var placed = ends.Where(e => e.At is not null && e.Extent > 0).OrderBy(e => e.At).ToList();
        return placed.Zip(placed.Skip(1)).All(p => Clear(p.First, p.First.At!.Value * length, p.Second, p.Second.At!.Value * length));
    }

    private static double Distance(SideEnd a, SideEnd b) => ((a.Extent + b.Extent) / 2) + Gap;

    private static bool Clear(SideEnd a, double at, SideEnd b, double bAt, double tolerance = 1e-6) => Math.Abs(at - bAt) >= Distance(a, b) - tolerance;

    private static bool Inside(SideEnd end, double at, double usable, double tolerance = 1e-6) =>
        at - (end.Extent / 2) >= -tolerance && at + (end.Extent / 2) <= usable + tolerance;
}

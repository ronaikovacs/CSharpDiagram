using Csd.Core.Contracts;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// Unpositioned boxes go into grid cells (widest box + 60 by tallest box + 60) from (40, 40), row-major in file order,
/// skipping cells where the box or its notes would overlap anything already placed (D-32).
/// </summary>
internal sealed class GridLayout : IAutoLayout
{
    private const double Origin = 40;
    private const double Gap = 60;
    private const double Clearance = 20;

    public IReadOnlyList<Box> Place(IReadOnlyList<Box> boxes, IReadOnlyDictionary<string, IReadOnlyList<Rect>> attached, IReadOnlyList<Rect> obstacles)
    {
        var occupied = new List<Rect>(obstacles);
        foreach (var box in boxes.Where(b => b.Positioned))
        {
            occupied.AddRange(Footprint(box, box.Bounds.X, box.Bounds.Y, attached));
        }

        var free = boxes.Where(b => !b.Positioned).ToList();
        if (free.Count == 0)
        {
            return boxes;
        }

        var cellWidth = free.Max(b => b.Bounds.Width) + Gap;
        var cellHeight = free.Max(b => b.Bounds.Height) + Gap;
        var columns = (int)Math.Ceiling(Math.Sqrt(free.Count));
        var placed = new Dictionary<string, Box>(StringComparer.Ordinal);
        var cell = 0;
        foreach (var box in free)
        {
            while (true)
            {
                var x = Origin + (cell % columns * cellWidth);
                var y = Origin + (cell / columns * cellHeight);
                cell++;
                var footprint = Footprint(box, x, y, attached);
                if (!footprint.Any(f => occupied.Any(o => Overlaps(f, o))))
                {
                    occupied.AddRange(footprint);
                    placed[box.Id] = box with { Bounds = box.Bounds with { X = x, Y = y } };
                    break;
                }
            }
        }

        return [.. boxes.Select(b => placed.GetValueOrDefault(b.Id, b))];
    }

    private static List<Rect> Footprint(Box box, double x, double y, IReadOnlyDictionary<string, IReadOnlyList<Rect>> attached)
    {
        var result = new List<Rect> { box.Bounds with { X = x, Y = y } };
        if (attached.TryGetValue(box.Id, out var notes))
        {
            result.AddRange(notes.Select(n => n with { X = x + n.X, Y = y + n.Y }));
        }

        return result;
    }

    private static bool Overlaps(Rect a, Rect b) =>
        a.X < b.X + b.Width + Clearance && b.X < a.X + a.Width + Clearance &&
        a.Y < b.Y + b.Height + Clearance && b.Y < a.Y + a.Height + Clearance;
}

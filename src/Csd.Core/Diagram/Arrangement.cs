using Csd.Core.Contracts;
using Csd.Core.Diagram.Internal;

namespace Csd.Core.Diagram;

/// <summary>The layered auto-arrange (T-0110, ADR 0010): new positions for boxes, written by the <c>arrange</c> edit.</summary>
public static class Arrangement
{
    /// <summary>
    /// New top-left corners for <paramref name="boxes"/> (every box of <paramref name="model"/> when null), laid out in layers
    /// with base types above derived types. The arranged boxes keep the top-left corner of their bounds (D-194); a box's notes
    /// count as part of it, so they don't overlap other boxes. Unknown ids are ignored.
    /// </summary>
    /// <param name="model">The drawn diagram.</param>
    /// <param name="boxes">The boxes to arrange; null: all; empty: none.</param>
    /// <param name="grid">The host's grid, if any: the gaps grow by it, so snapping each corner cannot make boxes overlap.</param>
    public static IReadOnlyDictionary<string, Point> Layered(DiagramModel model, IReadOnlyCollection<string>? boxes = null, double? grid = null)
    {
        ArgumentNullException.ThrowIfNull(model);
        var ids = boxes is null ? null : new HashSet<string>(boxes, StringComparer.Ordinal);
        var chosen = model.Boxes.Where(b => ids is null || ids.Contains(b.Id)).ToList();
        return LayeredLayout.Arrange(chosen, model.Edges, model.Notes, grid ?? 0);
    }
}

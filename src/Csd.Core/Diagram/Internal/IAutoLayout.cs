using Csd.Core.Contracts;

namespace Csd.Core.Diagram.Internal;

/// <summary>Places the boxes without <c>Position</c> (Strategy, ADR 0009; MSAGL may replace the grid later).</summary>
internal interface IAutoLayout
{
    /// <summary>Returns the boxes in the same order; positioned boxes keep their bounds.</summary>
    /// <param name="boxes">All visible boxes; unpositioned ones still at (0, 0).</param>
    /// <param name="attached">Per box id, the bounds of its notes relative to the box's top-left corner.</param>
    /// <param name="obstacles">Absolute rectangles to keep clear (free notes).</param>
    IReadOnlyList<Box> Place(IReadOnlyList<Box> boxes, IReadOnlyDictionary<string, IReadOnlyList<Rect>> attached, IReadOnlyList<Rect> obstacles);
}

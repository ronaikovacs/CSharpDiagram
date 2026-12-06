using Csd.Core.Contracts;

namespace Csd.Core.Diagram.Internal;

/// <summary>Routes edges between placed boxes (Strategy, ADR 0009).</summary>
internal interface IEdgeRouter
{
    /// <summary>One route per edge, in the same order.</summary>
    /// <param name="boxes">The placed boxes.</param>
    /// <param name="obstacles">Other rectangles to keep clear (notes).</param>
    /// <param name="edges">The edges to route.</param>
    IReadOnlyList<Route> Route(IReadOnlyList<Box> boxes, IReadOnlyList<Rect> obstacles, IReadOnlyList<DerivedEdge> edges);
}

/// <summary>A routed edge (diagram-contract 4.2).</summary>
/// <param name="Points">Absolute polyline from the source border to the target border.</param>
/// <param name="Routed">Leading points from <c>From</c> + <c>Draw</c>: the anchor plus one per number; 0 without <c>Draw</c>.</param>
/// <param name="From">Where the edge leaves the source box.</param>
/// <param name="To">Where the edge meets the target box.</param>
internal sealed record Route(IReadOnlyList<Point> Points, int Routed, Anchor From, Anchor To);

namespace Csd.Core.Contracts;

/// <summary>Where an edge meets a box (diagram-contract 4.2).</summary>
/// <param name="Side">The side of the box.</param>
/// <param name="Position">0..1 along the side.</param>
/// <param name="Fixed">True if set with <c>From</c> / <c>To</c>.</param>
public sealed record Anchor(Side Side, double Position, bool Fixed);

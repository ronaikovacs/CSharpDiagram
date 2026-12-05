namespace Csd.Core.Contracts;

/// <summary>App settings for <c>diagram/edit</c> (diagram-contract 6.2).</summary>
/// <param name="TypeLevelEdgeForm">How type-level edge attributes are written (app-decisions).</param>
/// <param name="JogThreshold">Route segments shorter than this count as zero (csd-syntax 4.7).</param>
/// <param name="MinStub">Minimum length of a route's first segment (csd-syntax 4.7).</param>
/// <param name="Grid">Snap coordinates to this grid, if set.</param>
public sealed record EditSettings(TypeLevelEdgeForm TypeLevelEdgeForm, double JogThreshold, double MinStub, double? Grid = null);

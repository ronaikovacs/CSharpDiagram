namespace Csd.Core.Contracts;

/// <summary>A fixed canvas size from <c>Canvas(…)</c> (diagram-contract 4).</summary>
/// <param name="Width">Width in diagram units.</param>
/// <param name="Height">Height in diagram units.</param>
public sealed record CanvasSize(double Width, double Height);

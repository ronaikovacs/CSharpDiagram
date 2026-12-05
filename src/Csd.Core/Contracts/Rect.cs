namespace Csd.Core.Contracts;

/// <summary>A rectangle in diagram units (diagram-contract 3.1).</summary>
/// <param name="X">Left edge.</param>
/// <param name="Y">Top edge.</param>
/// <param name="Width">Width.</param>
/// <param name="Height">Height.</param>
public sealed record Rect(double X, double Y, double Width, double Height);

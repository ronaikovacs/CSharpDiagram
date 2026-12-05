namespace Csd.Core.Contracts;

/// <summary>A point in diagram units; origin top-left (diagram-contract 3.1).</summary>
/// <param name="X">Horizontal position.</param>
/// <param name="Y">Vertical position, growing downwards.</param>
public sealed record Point(double X, double Y);

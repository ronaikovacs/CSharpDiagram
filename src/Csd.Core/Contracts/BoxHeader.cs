namespace Csd.Core.Contracts;

/// <summary>The header of a box (diagram-contract 4.1).</summary>
/// <param name="Name">As displayed, e.g. "Repository&lt;T&gt;" or "Order.OrderState".</param>
/// <param name="Italic">True for abstract types.</param>
/// <param name="Underline">True for static types.</param>
/// <param name="Stereotype">"interface", "record", … without « ».</param>
public sealed record BoxHeader(string Name, bool Italic, bool Underline, string? Stereotype = null);

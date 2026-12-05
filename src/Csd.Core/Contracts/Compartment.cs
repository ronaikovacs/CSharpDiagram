namespace Csd.Core.Contracts;

/// <summary>A compartment of a box (diagram-contract 4.1).</summary>
/// <param name="Kind">What the compartment lists.</param>
/// <param name="Top">Y offset of the separator line, relative to the box's top.</param>
/// <param name="Lines">The member lines.</param>
public sealed record Compartment(CompartmentKind Kind, double Top, IReadOnlyList<MemberLine> Lines);

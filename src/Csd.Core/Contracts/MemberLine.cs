namespace Csd.Core.Contracts;

/// <summary>One member in a compartment, fully formatted by the engine (diagram-contract 4.1).</summary>
/// <param name="Id">Member id (diagram-contract 3.2).</param>
/// <param name="Text">The formatted text, e.g. "+ AddLine(product : Product, qty : int)".</param>
/// <param name="Italic">True for abstract members.</param>
/// <param name="Underline">True for static members.</param>
/// <param name="Baseline">Y offset of the text baseline, relative to the box's top.</param>
/// <param name="Source">The declaration, for "Go to Code".</param>
/// <param name="Access">As written, or the C# default (e.g. public in an interface).</param>
/// <param name="Doc">Doc comment summary as plain text, for tooltips.</param>
/// <param name="Spec">The member as the member form shows it; absent when <c>editMember</c> / <c>deleteMember</c> do not apply.</param>
/// <param name="NoEdge">True if the member is listed only because of <c>NoEdge</c>; without it the member would be an edge (D-90).</param>
public sealed record MemberLine(
    string Id,
    string Text,
    bool Italic,
    bool Underline,
    double Baseline,
    Range Source,
    Access Access,
    string? Doc = null,
    bool? NoEdge = null,
    MemberSpec? Spec = null);

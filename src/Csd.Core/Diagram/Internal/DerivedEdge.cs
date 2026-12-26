using Csd.Core.Contracts;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Diagram.Internal;

/// <summary>An edge before geometry: ends, kind, label texts and the attributes that shape its route.</summary>
internal sealed record DerivedEdge(
    string Id,
    EdgeKind Kind,
    string Source,
    string Target,
    EdgeOrigin Origin)
{
    /// <summary>Member edges: the member id.</summary>
    public string? Member { get; init; }

    /// <summary>Association target multiplicity (derived or overridden).</summary>
    public string? Multiplicity { get; init; }

    /// <summary>Association owner multiplicity, if given.</summary>
    public string? OwnerMultiplicity { get; init; }

    /// <summary>Qualified associations: the qualifiers; otherwise empty.</summary>
    public IReadOnlyList<QualifierPart> Qualifiers { get; init; } = [];

    /// <summary>One line per qualifier, <c>name : type</c>; without a name <c>key</c> or, of several, <c>Item1</c> … (csd-syntax 5.1).</summary>
    public IReadOnlyList<string> QualifierLines =>
        [.. Qualifiers.Select((q, i) => $"{q.Name ?? (Qualifiers.Count == 1 ? "key" : $"Item{i + 1}")} : {q.Type}")];

    /// <summary>Qualified associations: the size of the qualifier box, once measured.</summary>
    public (double Width, double Height)? QualifierSize { get; init; }

    /// <summary>Lines to a generic base type: the lines of the binding label, <c>«bind» T → Order</c>, or <c>«bind»</c> and one line per binding; empty when no type parameter is given a type of another name.</summary>
    public IReadOnlyList<string> Binding { get; init; } = [];

    /// <summary>Member edges: the role name (visibility symbol and member name).</summary>
    public string? RoleName { get; init; }

    /// <summary>Member edges of static members: the role name is underlined.</summary>
    public bool RoleUnderline { get; init; }

    public A.From? From { get; init; }

    public A.To? To { get; init; }

    public A.Draw? Draw { get; init; }

    public A.Label? Label { get; init; }

    /// <summary>The side a free start must keep, because the source box was sized for it (T-0168).</summary>
    public Side? KeepFrom { get; init; }

    /// <summary>The side a free end must keep, because the target box was sized for it.</summary>
    public Side? KeepTo { get; init; }

    /// <summary>Generalization and realization: the router prefers leaving the source at the top and entering the target at the bottom.</summary>
    public bool IsHierarchy => Kind is EdgeKind.Generalization or EdgeKind.Realization;

    /// <summary>UML tree style when the base is above: leave at the top, enter at the bottom, where the lines share the middle (D-34).</summary>
    public bool IsTree(Rect source, Rect target) => IsHierarchy && target.Y + target.Height <= source.Y;

    /// <summary>How much of <paramref name="side"/> of the source box the qualifier box takes; 0 without one.</summary>
    public double QualifierExtent(Side side) => QualifierSize is not { } size ? 0 : side is Side.Top or Side.Bottom ? size.Width : size.Height;
}

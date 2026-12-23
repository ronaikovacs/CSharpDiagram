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

    /// <summary>Qualified associations: one line per qualifier, <c>key : K</c>; otherwise empty.</summary>
    public IReadOnlyList<string> Qualifiers { get; init; } = [];

    /// <summary>Member edges: the role name (visibility symbol and member name).</summary>
    public string? RoleName { get; init; }

    /// <summary>Member edges of static members: the role name is underlined.</summary>
    public bool RoleUnderline { get; init; }

    public A.From? From { get; init; }

    public A.To? To { get; init; }

    public A.Draw? Draw { get; init; }

    public A.Label? Label { get; init; }

    /// <summary>Generalization and realization: the router prefers leaving the source at the top and entering the target at the bottom.</summary>
    public bool IsHierarchy => Kind is EdgeKind.Generalization or EdgeKind.Realization;
}

namespace Csd.Core.Contracts;

/// <summary>The kind of an edge; it decides markers and line style (diagram-contract 4.2).</summary>
public enum EdgeKind
{
    /// <summary>Inheritance from a base class.</summary>
    Generalization,

    /// <summary>Implementation of an interface.</summary>
    Realization,

    /// <summary>A plain association.</summary>
    Association,

    /// <summary>An aggregation (hollow diamond).</summary>
    Aggregation,

    /// <summary>A composition (filled diamond).</summary>
    Composition,

    /// <summary>A dependency (dashed arrow).</summary>
    Dependency,

    /// <summary>A nested type (⊕ at the containing type).</summary>
    Nesting,
}

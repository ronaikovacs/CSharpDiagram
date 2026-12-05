namespace Csd.Core.Contracts;

/// <summary>The kinds a member edge can be switched to with <see cref="SetEdgeKindEdit"/> (diagram-contract 5.1, 5.2).</summary>
public enum MemberEdgeKind
{
    /// <summary>A plain association; removes <c>Aggregation</c> / <c>Composition</c>.</summary>
    Association,

    /// <summary>An aggregation.</summary>
    Aggregation,

    /// <summary>A composition.</summary>
    Composition,

    /// <summary>No edge: the member is shown as a line in its compartment.</summary>
    None,
}

namespace Csd.Core.Contracts;

/// <summary>What an edge label shows (diagram-contract 4.2).</summary>
public enum LabelRole
{
    /// <summary>The member name at the target end.</summary>
    RoleName,

    /// <summary>The multiplicity at the target end.</summary>
    Multiplicity,

    /// <summary>The multiplicity at the owner (source) end.</summary>
    OwnerMultiplicity,
}

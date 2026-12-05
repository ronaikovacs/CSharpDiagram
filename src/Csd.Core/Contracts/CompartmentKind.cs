namespace Csd.Core.Contracts;

/// <summary>What a compartment lists (diagram-contract 4.1).</summary>
public enum CompartmentKind
{
    /// <summary>Fields and properties.</summary>
    Attributes,

    /// <summary>Methods, constructors, indexers, operators and events.</summary>
    Operations,

    /// <summary>Enum literals.</summary>
    Literals,
}

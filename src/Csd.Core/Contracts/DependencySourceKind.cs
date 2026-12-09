namespace Csd.Core.Contracts;

/// <summary>One place a dependency can come from (diagram-contract 4, csd-syntax 5.3).</summary>
public enum DependencySourceKind
{
    /// <summary>Parameter types of methods and indexers.</summary>
    Parameter,

    /// <summary>Return types of methods and indexers.</summary>
    ReturnType,

    /// <summary>Parameter types of constructors.</summary>
    ConstructorParameter,

    /// <summary>Types in <c>where</c> constraints.</summary>
    GenericConstraint,

    /// <summary>Type arguments of base types.</summary>
    BaseTypeArgument,

    /// <summary>Delegate types of events and their type arguments.</summary>
    EventType,
}

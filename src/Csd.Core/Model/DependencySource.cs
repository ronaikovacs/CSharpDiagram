namespace Csd.Core.Model;

/// <summary>Where a dependency comes from (csd-syntax 5.3). Values combine with <c>|</c>.</summary>
[Flags]
public enum DependencySource
{
    /// <summary>No source.</summary>
    None = 0,

    /// <summary>Parameter types of methods and indexers.</summary>
    Parameter = 1,

    /// <summary>Return types of methods and indexers.</summary>
    ReturnType = 2,

    /// <summary>Parameter types of constructors.</summary>
    ConstructorParameter = 4,

    /// <summary>Types in <c>where</c> constraints.</summary>
    GenericConstraint = 8,

    /// <summary>Type arguments of base types.</summary>
    BaseTypeArgument = 16,

    /// <summary>Delegate types of events and their type arguments.</summary>
    EventType = 32,

    /// <summary>All sources.</summary>
    All = Parameter | ReturnType | ConstructorParameter | GenericConstraint | BaseTypeArgument | EventType,
}

namespace Csd.Core.Contracts;

/// <summary>How type-level edge attributes are written (diagram-contract 6.2, csd-syntax 4.6).</summary>
public enum TypeLevelEdgeForm
{
    /// <summary>The generic form, e.g. <c>From&lt;IAggregateRoot&gt;(…)</c>.</summary>
    Generic,

    /// <summary>The string form, e.g. <c>From("IAggregateRoot", …)</c>.</summary>
    String,
}

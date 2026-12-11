namespace Csd.Core.Contracts;

/// <summary>
/// A member as the member form shows and edits it (diagram-contract 4.1, D-145): read from the model for
/// <c>editMember</c>, sent with <c>addMember</c> and <c>editMember</c>.
/// </summary>
/// <param name="Kind">Field, property, method, constructor, event or enum literal.</param>
/// <param name="Name">The C# identifier; constructors: the type's name (without type parameters).</param>
/// <param name="Access">The access; interface members and enum literals: the C# default, never written.</param>
/// <param name="Type">The full C# type as written (not the element type); a method's return type (<c>void</c> when absent); an event's delegate type; absent for literals and constructors.</param>
/// <param name="Multiplicity">Fields and properties: applied to <paramref name="Type"/> as <c>setMultiplicity</c> does; in the model, the current one if it is 1, 0..1 or *.</param>
/// <param name="IsStatic">True for <c>static</c>, also for <c>const</c> fields; <c>editMember</c> keeps <c>const</c> while it stays true.</param>
/// <param name="Modifier"><c>abstract</c>, <c>virtual</c> or <c>override</c>.</param>
/// <param name="IsReadonly">Fields only: <c>readonly</c>.</param>
/// <param name="Accessors">Properties only: the accessor list.</param>
/// <param name="Parameters">Methods and constructors: the parameters in order.</param>
public sealed record MemberSpec(
    MemberSpecKind Kind,
    string Name,
    Access Access,
    string? Type = null,
    Multiplicity? Multiplicity = null,
    bool? IsStatic = null,
    MemberModifier? Modifier = null,
    bool? IsReadonly = null,
    PropertyAccessors? Accessors = null,
    IReadOnlyList<ParameterSpec>? Parameters = null);

/// <summary>One method or constructor parameter in a <see cref="MemberSpec"/>.</summary>
/// <param name="Name">The parameter name.</param>
/// <param name="Type">The C# type as written, without <c>ref</c> / <c>out</c> / <c>in</c> / <c>params</c>.</param>
public sealed record ParameterSpec(string Name, string Type);

/// <summary>The member kinds the member form offers (diagram-contract 4.1).</summary>
public enum MemberSpecKind
{
    /// <summary>A field.</summary>
    Field,
    /// <summary>A property.</summary>
    Property,
    /// <summary>A method.</summary>
    Method,
    /// <summary>An instance constructor (D-184).</summary>
    Constructor,
    /// <summary>An event.</summary>
    Event,
    /// <summary>An enum literal.</summary>
    Literal,
}

/// <summary>The inheritance modifier of a member.</summary>
public enum MemberModifier
{
    /// <summary>None.</summary>
    None,
    /// <summary><c>abstract</c>.</summary>
    Abstract,
    /// <summary><c>virtual</c>.</summary>
    Virtual,
    /// <summary><c>override</c>.</summary>
    Override,
}

/// <summary>The accessor list of a property.</summary>
public enum PropertyAccessors
{
    /// <summary><c>{ get; }</c>.</summary>
    Get,
    /// <summary><c>{ get; set; }</c>.</summary>
    GetSet,
    /// <summary><c>{ get; init; }</c>.</summary>
    GetInit,
}

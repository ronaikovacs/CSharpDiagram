using Microsoft.CodeAnalysis;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Model;

/// <summary>A member of a type (csd-syntax 3.2).</summary>
/// <param name="Id">Member id (diagram-contract 3.2), e.g. <c>Shop.Orders.Order::AddLine(Product,int)</c>.</param>
/// <param name="Name">The name as used in the id, e.g. <c>AddLine</c>, <c>Order</c>, <c>this</c>, <c>operator+</c>.</param>
/// <param name="Kind">The kind of member.</param>
/// <param name="Visibility">Accessibility with defaults applied.</param>
/// <param name="IsStatic">True if written <c>static</c> (or <c>const</c>).</param>
/// <param name="IsAbstract">True if written <c>abstract</c>.</param>
/// <param name="Type">Field, property, event or indexer type; method or operator return type; null for constructors and enum literals.</param>
/// <param name="Parameters">Parameters of methods, constructors, indexers and operators.</param>
/// <param name="Accessors">Accessor keywords in order: <c>get</c>, <c>set</c>, <c>init</c>, <c>add</c>, <c>remove</c>. Accessor modifiers (<c>private set</c>) are not kept.</param>
/// <param name="TypeParameters">Type parameters of a generic method.</param>
/// <param name="Constraints">Type constraints of a generic method.</param>
/// <param name="Attributes">Diagram attributes on the member.</param>
/// <param name="Doc">Doc comment summary as plain text, or null.</param>
/// <param name="Source">The declaration (for synthesized members: what they were synthesized from).</param>
/// <param name="Syntax">The declaration syntax (the variable declarator for fields and field-like events, whose <c>Source</c> is the whole declaration); null when synthesized.</param>
/// <param name="IsSynthesized">True for members created by record expansion or a delegate's <c>Invoke</c>.</param>
public sealed record MemberDecl(
    string Id,
    string Name,
    MemberKind Kind,
    Visibility Visibility,
    bool IsStatic,
    bool IsAbstract,
    TypeRef? Type,
    IReadOnlyList<ParameterDecl> Parameters,
    IReadOnlyList<string> Accessors,
    IReadOnlyList<string> TypeParameters,
    IReadOnlyList<TypeConstraint> Constraints,
    IReadOnlyList<DiagramAttribute> Attributes,
    string? Doc,
    Range Source,
    SyntaxNode? Syntax,
    bool IsSynthesized)
{
    /// <summary>The modifier keywords as written (<c>public</c>, <c>static</c>, <c>virtual</c>, <c>readonly</c>, <c>const</c>, …), in order; empty when synthesized.</summary>
    public IReadOnlyList<string> Modifiers { get; init; } = [];
}

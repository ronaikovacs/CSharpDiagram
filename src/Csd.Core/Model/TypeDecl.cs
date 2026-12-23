using Csd.Core.Contracts;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Model;

/// <summary>A type declared in the file; partial parts are merged (csd-syntax 3.1).</summary>
/// <param name="Id">Type id (diagram-contract 3.2), e.g. <c>Shop.Data.Repository`1</c>.</param>
/// <param name="Name">The simple name without type parameters.</param>
/// <param name="Namespace">The namespace; empty for the global namespace.</param>
/// <param name="ContainingTypeId">Id of the containing type for nested types, or null.</param>
/// <param name="Kind">The kind of type.</param>
/// <param name="Visibility">Accessibility with defaults applied.</param>
/// <param name="IsAbstract">True if written <c>abstract</c>.</param>
/// <param name="IsStatic">True if written <c>static</c>.</param>
/// <param name="IsSealed">True if written <c>sealed</c>.</param>
/// <param name="IsPartial">True if any part is written <c>partial</c>.</param>
/// <param name="TypeParameters">Type parameter names in order.</param>
/// <param name="Constraints">Type constraints of the type parameters.</param>
/// <param name="BaseTypes">Base class and interfaces as written, in base-list order; duplicates across parts removed. Not the underlying type of an enum.</param>
/// <param name="Members">Members in file order across parts; nested types are not members.</param>
/// <param name="Attributes">Diagram attributes from all parts, in file order.</param>
/// <param name="Doc">Doc comment summary as plain text, or null.</param>
/// <param name="Source">The first part's declaration, attributes included, doc comment excluded.</param>
/// <param name="Parts">The declaration syntax of every part, in file order.</param>
public sealed record TypeDecl(
    string Id,
    string Name,
    string Namespace,
    string? ContainingTypeId,
    TypeKind Kind,
    Visibility Visibility,
    bool IsAbstract,
    bool IsStatic,
    bool IsSealed,
    bool IsPartial,
    IReadOnlyList<string> TypeParameters,
    IReadOnlyList<TypeConstraint> Constraints,
    IReadOnlyList<TypeRef> BaseTypes,
    IReadOnlyList<MemberDecl> Members,
    IReadOnlyList<DiagramAttribute> Attributes,
    string? Doc,
    Range Source,
    IReadOnlyList<MemberDeclarationSyntax> Parts)
{
    /// <summary>Per constrained type parameter, all its constraints as written, <c>class, IEntity, new()</c>, from the first part that has them.</summary>
    public IReadOnlyDictionary<string, string> ConstraintTexts { get; init; } = new Dictionary<string, string>();
}

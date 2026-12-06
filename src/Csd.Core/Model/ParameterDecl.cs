namespace Csd.Core.Model;

/// <summary>A parameter of a method, constructor, indexer, operator or delegate.</summary>
/// <param name="Name">The parameter name.</param>
/// <param name="Type">The parameter type.</param>
/// <param name="Modifier"><c>ref</c>, <c>out</c>, <c>in</c>, <c>params</c>, <c>this</c> or <c>ref readonly</c>, or null.</param>
/// <param name="HasDefault">True if the parameter has a default value.</param>
/// <param name="Attributes">Diagram attributes on the parameter.</param>
public sealed record ParameterDecl(string Name, TypeRef Type, string? Modifier, bool HasDefault, IReadOnlyList<DiagramAttribute> Attributes);

using Csd.Core.Contracts;
using Microsoft.CodeAnalysis;
using Diagnostic = Csd.Core.Contracts.Diagnostic;

namespace Csd.Core.Model;

/// <summary>The parsed contents of one <c>.csd</c> file (immutable).</summary>
/// <param name="Tree">The Roslyn syntax tree; Editing computes text spans from it (D-01).</param>
/// <param name="File">Settings from the file-level <c>[diagram: …]</c> lists.</param>
/// <param name="Usings">All using directives, at file level and inside namespaces.</param>
/// <param name="Types">All types, nested types included, partial parts merged, in file order of their first part.</param>
/// <param name="Diagnostics">Syntax errors and the Model's own warnings and info messages.</param>
public sealed record CsdModel(
    SyntaxTree Tree,
    FileSettings File,
    IReadOnlyList<UsingDirective> Usings,
    IReadOnlyList<TypeDecl> Types,
    IReadOnlyList<Diagnostic> Diagnostics)
{
    /// <summary>The type with the given id (diagram-contract 3.2), or null.</summary>
    public TypeDecl? FindType(string id) => Types.FirstOrDefault(t => t.Id == id);
}

using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Csd.Core.Model;

/// <summary>A diagram attribute (csd-syntax 4.2) with typed arguments. One nested record per attribute.</summary>
/// <param name="Syntax">The attribute in the text, for Editing.</param>
public abstract record DiagramAttribute(AttributeSyntax Syntax);

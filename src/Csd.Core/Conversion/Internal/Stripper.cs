using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Csd.Core.Conversion.Internal;

/// <summary>
/// Removes what a <c>.csd</c> does not keep (csd-syntax 6.1 step 3, D-76): bodies, initializers (not of <c>const</c>
/// fields or enum members), real attributes, all trivia, the modifiers <c>async</c>, <c>partial</c> and <c>extern</c>,
/// destructors and static constructors. Type declarations are not visited here; <see cref="TypeWriter"/> handles them.
/// </summary>
internal sealed class Stripper : CSharpSyntaxRewriter
{
    private static readonly Stripper Instance = new();

    private Stripper()
        : base(visitIntoStructuredTrivia: false)
    {
    }

    /// <summary>The stripped node's text on one line or, for members with accessor lists that had bodies, a few lines.</summary>
    public static string? Text(SyntaxNode node)
    {
        var stripped = Instance.Visit(node);
        return stripped?.NormalizeWhitespace("    ", "\n").ToFullString();
    }

    public override SyntaxTrivia VisitTrivia(SyntaxTrivia trivia) => default;

    public override SyntaxNode? VisitAttributeList(AttributeListSyntax node) => null;

    public override SyntaxNode? VisitDestructorDeclaration(DestructorDeclarationSyntax node) => null;

    public override SyntaxNode? VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
    {
        if (node.Modifiers.Any(SyntaxKind.StaticKeyword))
        {
            // A static constructor is not part of the class's interface (and would share the instance constructor's id).
            return null;
        }

        var c = (ConstructorDeclarationSyntax)base.VisitConstructorDeclaration(node)!;
        return c.WithInitializer(null).WithBody(null).WithExpressionBody(null).WithSemicolonToken(Semicolon()).WithModifiers(Modifiers(c.Modifiers));
    }

    public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        var m = (MethodDeclarationSyntax)base.VisitMethodDeclaration(node)!;
        return m.WithBody(null).WithExpressionBody(null).WithSemicolonToken(Semicolon()).WithModifiers(Modifiers(m.Modifiers));
    }

    public override SyntaxNode? VisitOperatorDeclaration(OperatorDeclarationSyntax node)
    {
        var o = (OperatorDeclarationSyntax)base.VisitOperatorDeclaration(node)!;
        return o.WithBody(null).WithExpressionBody(null).WithSemicolonToken(Semicolon()).WithModifiers(Modifiers(o.Modifiers));
    }

    public override SyntaxNode? VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax node)
    {
        var o = (ConversionOperatorDeclarationSyntax)base.VisitConversionOperatorDeclaration(node)!;
        return o.WithBody(null).WithExpressionBody(null).WithSemicolonToken(Semicolon()).WithModifiers(Modifiers(o.Modifiers));
    }

    public override SyntaxNode? VisitPropertyDeclaration(PropertyDeclarationSyntax node)
    {
        var p = (PropertyDeclarationSyntax)base.VisitPropertyDeclaration(node)!;
        if (p.ExpressionBody is not null)
        {
            p = p.WithExpressionBody(null).WithAccessorList(GetOnly());
        }

        return p.WithInitializer(null).WithSemicolonToken(default).WithModifiers(Modifiers(p.Modifiers));
    }

    public override SyntaxNode? VisitIndexerDeclaration(IndexerDeclarationSyntax node)
    {
        var i = (IndexerDeclarationSyntax)base.VisitIndexerDeclaration(node)!;
        if (i.ExpressionBody is not null)
        {
            i = i.WithExpressionBody(null).WithAccessorList(GetOnly());
        }

        return i.WithSemicolonToken(default).WithModifiers(Modifiers(i.Modifiers));
    }

    public override SyntaxNode? VisitAccessorDeclaration(AccessorDeclarationSyntax node)
    {
        var a = (AccessorDeclarationSyntax)base.VisitAccessorDeclaration(node)!;
        return a.WithBody(null).WithExpressionBody(null).WithSemicolonToken(Semicolon());
    }

    public override SyntaxNode? VisitEventDeclaration(EventDeclarationSyntax node)
    {
        // An event with add/remove accessors becomes a field-like event (D-76); an explicit interface event keeps its
        // interface, with bodiless accessors.
        var e = (EventDeclarationSyntax)base.VisitEventDeclaration(node)!;
        if (e.ExplicitInterfaceSpecifier is not null)
        {
            return e.WithModifiers(Modifiers(e.Modifiers));
        }

        return EventFieldDeclaration(
            default,
            Modifiers(e.Modifiers),
            VariableDeclaration(e.Type, SingletonSeparatedList(VariableDeclarator(e.Identifier))));
    }

    public override SyntaxNode? VisitFieldDeclaration(FieldDeclarationSyntax node)
    {
        var f = (FieldDeclarationSyntax)base.VisitFieldDeclaration(node)!;
        return f.Modifiers.Any(SyntaxKind.ConstKeyword) ? f : f.WithDeclaration(WithoutInitializers(f.Declaration));
    }

    public override SyntaxNode? VisitEventFieldDeclaration(EventFieldDeclarationSyntax node)
    {
        var f = (EventFieldDeclarationSyntax)base.VisitEventFieldDeclaration(node)!;
        return f.WithDeclaration(WithoutInitializers(f.Declaration));
    }

    private static VariableDeclarationSyntax WithoutInitializers(VariableDeclarationSyntax declaration) =>
        declaration.WithVariables(SeparatedList(declaration.Variables.Select(v => v.WithInitializer(null))));

    private static SyntaxTokenList Modifiers(SyntaxTokenList modifiers) =>
        TokenList(modifiers.Where(m => !m.IsKind(SyntaxKind.AsyncKeyword) && !m.IsKind(SyntaxKind.PartialKeyword) && !m.IsKind(SyntaxKind.ExternKeyword)));

    private static SyntaxToken Semicolon() => Token(SyntaxKind.SemicolonToken);

    private static AccessorListSyntax GetOnly() =>
        AccessorList(SingletonList(AccessorDeclaration(SyntaxKind.GetAccessorDeclaration).WithSemicolonToken(Semicolon())));
}

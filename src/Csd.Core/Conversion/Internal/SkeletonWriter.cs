using System.Globalization;
using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Csd.Core.Conversion.Internal;

/// <summary>csd-syntax 6.3: diagram attributes out, bodies in, one file per top-level type (D-199, D-200).</summary>
internal static class SkeletonWriter
{
    private sealed record TopLevel(string Namespace, string Name, int Arity, MemberDeclarationSyntax Declaration);

    public static IReadOnlyList<GeneratedFile> Files(string csdText, CancellationToken cancellationToken)
    {
        var root = (CompilationUnitSyntax)CSharpSyntaxTree.ParseText(csdText, Syntax.Options, cancellationToken: cancellationToken).GetRoot(cancellationToken);
        var usings = root.Usings.Where(u => !IsCsd(u)).Select(u => u.WithoutTrivia().NormalizeWhitespace().ToFullString()).Distinct(StringComparer.Ordinal).ToList();
        var types = new List<TopLevel>();
        Collect(root.Members, "", types);

        // Same namespace and name: the arity decides the file name when they clash (D-200); partial parts share a file.
        var groups = types.GroupBy(t => (t.Namespace, t.Name, t.Arity)).ToList();
        var clashes = groups.GroupBy(g => (g.Key.Namespace, g.Key.Name)).Where(g => g.Count() > 1).SelectMany(g => g).Select(g => g.Key).ToHashSet();
        var files = new List<GeneratedFile>();
        foreach (var group in groups)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (ns, name, arity) = group.Key;
            var fileName = clashes.Contains(group.Key) && arity > 0 ? name + "{" + TypeParameters(group.First().Declaration) + "}" : name;
            var path = (ns.Length == 0 ? "" : ns.Replace('.', '/') + "/") + fileName + ".cs";
            var declarations = group.Select(t => (MemberDeclarationSyntax)Skeleton.Instance.Visit(t.Declaration)!).Select(Positional).ToList();
            files.Add(new GeneratedFile(path, Write(usings, ns, declarations)));
        }

        return files;
    }

    private static bool IsCsd(UsingDirectiveSyntax directive) =>
        directive.Alias is null && directive.StaticKeyword.IsKind(SyntaxKind.None) && directive.Name?.ToString() is "Csd" or "global::Csd";

    private static void Collect(SyntaxList<MemberDeclarationSyntax> members, string ns, List<TopLevel> types)
    {
        foreach (var member in members)
        {
            switch (member)
            {
                case BaseNamespaceDeclarationSyntax nested:
                    Collect(nested.Members, ns.Length == 0 ? nested.Name.ToString() : ns + "." + nested.Name, types);
                    break;
                case BaseTypeDeclarationSyntax type:
                    types.Add(new TopLevel(ns, type.Identifier.ValueText, (type as TypeDeclarationSyntax)?.TypeParameterList?.Parameters.Count ?? 0, type));
                    break;
                case DelegateDeclarationSyntax @delegate:
                    types.Add(new TopLevel(ns, @delegate.Identifier.ValueText, @delegate.TypeParameterList?.Parameters.Count ?? 0, @delegate));
                    break;
            }
        }
    }

    private static string TypeParameters(MemberDeclarationSyntax declaration) =>
        string.Join(",", ((declaration as TypeDeclarationSyntax)?.TypeParameterList ?? (declaration as DelegateDeclarationSyntax)?.TypeParameterList)!.Parameters.Select(p => p.Identifier.ValueText));

    private static string Write(List<string> usings, string ns, List<MemberDeclarationSyntax> declarations)
    {
        var text = new System.Text.StringBuilder();
        var all = usings.ToList();
        var body = string.Join("\n\n", declarations.Select(d => d.NormalizeWhitespace("    ", "\n").ToFullString().Trim('\n')));
        if (body.Contains("NotImplementedException", StringComparison.Ordinal) && !all.Contains("using System;"))
        {
            all.Insert(0, "using System;");
        }

        foreach (var directive in all)
        {
            text.Append(directive).Append('\n');
        }

        if (all.Count > 0)
        {
            text.Append('\n');
        }

        if (ns.Length > 0)
        {
            text.Append("namespace ").Append(ns).Append(";\n\n");
        }

        return text.Append(body).Append('\n').ToString();
    }

    /// <summary>
    /// csd-syntax 3.5: a record whose only members are one constructor and its <c>init</c> properties (same names, types and
    /// order; <c>set</c> for a non-readonly record struct), all public and without doc comments, written in positional form.
    /// </summary>
    private static MemberDeclarationSyntax Positional(MemberDeclarationSyntax declaration)
    {
        if (declaration is not RecordDeclarationSyntax { ParameterList: null, BaseList: null } record
            || record.Members.OfType<ConstructorDeclarationSyntax>().ToList() is not [{ Body: null, ExpressionBody: null } constructor]
            || !constructor.Modifiers.Any(SyntaxKind.PublicKeyword))
        {
            return declaration;
        }

        var properties = record.Members.OfType<PropertyDeclarationSyntax>().ToList();
        var parameters = constructor.ParameterList.Parameters;
        var setter = record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) && !record.Modifiers.Any(SyntaxKind.ReadOnlyKeyword)
            ? SyntaxKind.SetAccessorDeclaration
            : SyntaxKind.InitAccessorDeclaration;
        if (record.Members.Count != properties.Count + 1 || properties.Count != parameters.Count)
        {
            return declaration;
        }

        for (var i = 0; i < properties.Count; i++)
        {
            var property = properties[i];
            var parameter = parameters[i];
            if (property.Identifier.ValueText != parameter.Identifier.ValueText
                || property.Type.ToString() != parameter.Type?.ToString()
                || parameter.Modifiers.Count > 0 || parameter.Default is not null || parameter.AttributeLists.Count > 0
                || property.Modifiers.Count != 1 || !property.Modifiers.Any(SyntaxKind.PublicKeyword)
                || property.AttributeLists.Count > 0 || property.Initializer is not null
                || property.GetLeadingTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
                || property.AccessorList?.Accessors is not [{ Body: null, ExpressionBody: null, Modifiers.Count: 0 } get, { Body: null, ExpressionBody: null, Modifiers.Count: 0 } set]
                || !get.IsKind(SyntaxKind.GetAccessorDeclaration) || !set.IsKind(setter))
            {
                return declaration;
            }
        }

        return record
            .WithParameterList(ParameterList(SeparatedList(parameters.Select(p => p.WithoutTrivia()))))
            .WithOpenBraceToken(default)
            .WithMembers(default)
            .WithCloseBraceToken(default)
            .WithSemicolonToken(Token(SyntaxKind.SemicolonToken));
    }

    /// <summary>Removes diagram attributes and gives body-less members a throwing body (csd-syntax 6.3 steps 1–3).</summary>
    private sealed class Skeleton : CSharpSyntaxRewriter
    {
        public static readonly Skeleton Instance = new();

        private static readonly BlockSyntax Throwing = Block(ParseStatement("throw new NotImplementedException();"));
        private static readonly ArrowExpressionClauseSyntax ThrowingArrow = ArrowExpressionClause(ParseExpression("throw new NotImplementedException()"));

        public override SyntaxNode? VisitAttributeList(AttributeListSyntax node)
        {
            if (node.Target?.Identifier.ValueText == "diagram")
            {
                return null;
            }

            var kept = node.Attributes.Where(a => DiagramAttributeCatalog.Find(Simple(a.Name)) is null).ToList();
            return kept.Count == 0 ? null : node.WithAttributes(SeparatedList(kept));
        }

        public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
        {
            var visited = (MethodDeclarationSyntax)base.VisitMethodDeclaration(node)!;
            return NeedsBody(node, visited.Body, visited.ExpressionBody, visited.Modifiers) ? visited.WithBody(Throwing).WithSemicolonToken(default) : visited;
        }

        public override SyntaxNode? VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
        {
            var visited = (ConstructorDeclarationSyntax)base.VisitConstructorDeclaration(node)!;
            return NeedsBody(node, visited.Body, visited.ExpressionBody, visited.Modifiers) ? visited.WithBody(Throwing).WithSemicolonToken(default) : visited;
        }

        public override SyntaxNode? VisitDestructorDeclaration(DestructorDeclarationSyntax node)
        {
            var visited = (DestructorDeclarationSyntax)base.VisitDestructorDeclaration(node)!;
            return NeedsBody(node, visited.Body, visited.ExpressionBody, visited.Modifiers) ? visited.WithBody(Throwing).WithSemicolonToken(default) : visited;
        }

        public override SyntaxNode? VisitOperatorDeclaration(OperatorDeclarationSyntax node)
        {
            var visited = (OperatorDeclarationSyntax)base.VisitOperatorDeclaration(node)!;
            return NeedsBody(node, visited.Body, visited.ExpressionBody, visited.Modifiers) ? visited.WithBody(Throwing).WithSemicolonToken(default) : visited;
        }

        public override SyntaxNode? VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax node)
        {
            var visited = (ConversionOperatorDeclarationSyntax)base.VisitConversionOperatorDeclaration(node)!;
            return NeedsBody(node, visited.Body, visited.ExpressionBody, visited.Modifiers) ? visited.WithBody(Throwing).WithSemicolonToken(default) : visited;
        }

        /// <summary>Indexers and event accessors can't be automatic: <c>get;</c> becomes <c>get => throw …;</c> (step 3).</summary>
        public override SyntaxNode? VisitAccessorDeclaration(AccessorDeclarationSyntax node)
        {
            var visited = (AccessorDeclarationSyntax)base.VisitAccessorDeclaration(node)!;
            var owner = node.Parent?.Parent;
            var explicitOnly = owner is IndexerDeclarationSyntax or EventDeclarationSyntax;
            return explicitOnly && visited.Body is null && visited.ExpressionBody is null && owner is MemberDeclarationSyntax member && NeedsBody(member, null, null, member.Modifiers)
                ? visited.WithExpressionBody(ThrowingArrow).WithSemicolonToken(Token(SyntaxKind.SemicolonToken))
                : visited;
        }

        private static bool NeedsBody(MemberDeclarationSyntax original, BlockSyntax? body, ArrowExpressionClauseSyntax? arrow, SyntaxTokenList modifiers) =>
            body is null && arrow is null
            && original.Parent is not InterfaceDeclarationSyntax
            && !modifiers.Any(SyntaxKind.AbstractKeyword) && !modifiers.Any(SyntaxKind.ExternKeyword) && !modifiers.Any(SyntaxKind.PartialKeyword);

        private static string Simple(NameSyntax name) => name switch
        {
            QualifiedNameSyntax q => Simple(q.Right),
            AliasQualifiedNameSyntax a => a.Name.Identifier.ValueText,
            GenericNameSyntax g => g.Identifier.ValueText,
            SimpleNameSyntax s => s.Identifier.ValueText,
            _ => name.ToString(),
        };
    }
}

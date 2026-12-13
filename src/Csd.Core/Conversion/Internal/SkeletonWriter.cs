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
    /// <summary>A top-level type, with the <c>using</c> directives of the namespace blocks around it.</summary>
    private sealed record TopLevel(string Namespace, string Name, int Arity, MemberDeclarationSyntax Declaration, IReadOnlyList<string> NamespaceUsings);

    /// <summary>A base class's constructor parameters, for <c>: base(…)</c> (D-203).</summary>
    private sealed record BaseParameter(string Type, string Name);

    public static IReadOnlyList<GeneratedFile> Files(string csdText, CancellationToken cancellationToken)
    {
        var root = (CompilationUnitSyntax)CSharpSyntaxTree.ParseText(csdText, Syntax.Options, cancellationToken: cancellationToken).GetRoot(cancellationToken);
        // Global usings go into the first file only (once is enough, and they must come first).
        var globalUsings = root.Usings.Where(u => !u.GlobalKeyword.IsKind(SyntaxKind.None) && !IsCsd(u)).Select(Text).Distinct(StringComparer.Ordinal).ToList();
        var usings = root.Usings.Where(u => u.GlobalKeyword.IsKind(SyntaxKind.None) && !IsCsd(u)).Select(Text).Distinct(StringComparer.Ordinal).ToList();
        var types = new List<TopLevel>();
        Collect(root.Members, "", [], types);

        // Same namespace and name: the arity decides the file name when they clash (D-200); partial parts share a file.
        var groups = types.GroupBy(t => (t.Namespace, t.Name, t.Arity)).ToList();
        var clashes = groups.GroupBy(g => (g.Key.Namespace, g.Key.Name)).Where(g => g.Count() > 1).SelectMany(g => g).Select(g => g.Key).ToHashSet();
        var skeleton = new Skeleton(BaseConstructors(root));
        var files = new List<GeneratedFile>();
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in groups)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (ns, name, arity) = group.Key;
            var fileName = clashes.Contains(group.Key) && arity > 0 ? name + "{" + TypeParameters(group.First().Declaration) + "}" : name;
            var folder = ns.Length == 0 ? "" : ns.Replace("@", "", StringComparison.Ordinal).Replace('.', '/') + "/";
            var path = folder + fileName + ".cs";
            for (var n = 2; !paths.Add(path); n++)
            {
                // Order and order clash on Windows and macOS.
                path = folder + fileName + "_" + n.ToString(CultureInfo.InvariantCulture) + ".cs";
            }

            var declarations = group.Select(t => (MemberDeclarationSyntax)skeleton.Visit(Positional(WithoutDiagramAttributes(t.Declaration)))!).ToList();
            var namespaceUsings = group.SelectMany(t => t.NamespaceUsings).Distinct(StringComparer.Ordinal).ToList();
            files.Add(new GeneratedFile(path, Write(files.Count == 0 ? globalUsings : [], usings, ns, namespaceUsings, declarations)));
        }

        return files;
    }

    /// <summary>
    /// Diagram attributes and <c>[diagram: …]</c> out (step 1). Whole lists are removed keeping their leading trivia, so the doc
    /// comment in front of them stays.
    /// </summary>
    private static MemberDeclarationSyntax WithoutDiagramAttributes(MemberDeclarationSyntax declaration)
    {
        static bool IsDiagram(AttributeSyntax attribute) => DiagramAttributeCatalog.Find(Simple(attribute.Name)) is not null;
        var lists = declaration.DescendantNodesAndSelf().OfType<AttributeListSyntax>().ToList();
        var whole = lists.Where(l => l.Target?.Identifier.ValueText == "diagram" || l.Attributes.All(IsDiagram)).ToList();
        var partly = lists.Except(whole).Where(l => l.Attributes.Any(IsDiagram)).ToList();
        var result = declaration.ReplaceNodes(partly, (original, _) => original.WithAttributes(SeparatedList(original.Attributes.Where(a => !IsDiagram(a)))));
        var removable = result.DescendantNodesAndSelf().OfType<AttributeListSyntax>()
            .Where(l => l.Target?.Identifier.ValueText == "diagram" || (l.Attributes.Count > 0 && l.Attributes.All(IsDiagram)))
            .ToList();
        return result.RemoveNodes(removable, SyntaxRemoveOptions.KeepLeadingTrivia)!;
    }

    private static string Simple(NameSyntax name) => name switch
    {
        QualifiedNameSyntax q => Simple(q.Right),
        AliasQualifiedNameSyntax a => a.Name.Identifier.ValueText,
        SimpleNameSyntax s => s.Identifier.ValueText,
        _ => name.ToString(),
    };

    /// <summary>
    /// Non-generic classes and records of the file without a parameterless constructor → the parameters of their first
    /// constructor that is not private (a positional record: its parameter list), so a derived constructor can call it:
    /// <c>: base(name, default(int)!)</c> (D-203). A <c>.csd</c> has no constructor initializers, and C# needs one there even when
    /// the body throws. Bases with <c>ref</c>, <c>out</c> or <c>in</c> parameters are left out.
    /// </summary>
    private static Dictionary<string, IReadOnlyList<BaseParameter>> BaseConstructors(CompilationUnitSyntax root)
    {
        var result = new Dictionary<string, IReadOnlyList<BaseParameter>>(StringComparer.Ordinal);
        foreach (var type in root.DescendantNodes().OfType<TypeDeclarationSyntax>().Where(t => t is ClassDeclarationSyntax || t is RecordDeclarationSyntax { ClassOrStructKeyword.RawKind: not (int)SyntaxKind.StructKeyword }))
        {
            if (type.TypeParameterList is not null)
            {
                continue;
            }

            var lists = type.Members.OfType<ConstructorDeclarationSyntax>().Where(c => !c.Modifiers.Any(SyntaxKind.StaticKeyword)).Select(c => (c.ParameterList, Private: c.Modifiers.Any(SyntaxKind.PrivateKeyword) || !c.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword) || m.IsKind(SyntaxKind.ProtectedKeyword) || m.IsKind(SyntaxKind.InternalKeyword)))).ToList();
            if (type.ParameterList is { } primary)
            {
                lists.Insert(0, (primary, false));
            }

            if (lists.Count == 0 || lists.Any(l => l.ParameterList.Parameters.All(p => p.Default is not null || p.Modifiers.Any(SyntaxKind.ParamsKeyword))))
            {
                continue;
            }

            var chosen = lists.FirstOrDefault(l => !l.Private).ParameterList;
            if (chosen is not null && chosen.Parameters.All(p => !p.Modifiers.Any(m => m.IsKind(SyntaxKind.RefKeyword) || m.IsKind(SyntaxKind.OutKeyword) || m.IsKind(SyntaxKind.InKeyword))))
            {
                result.TryAdd(type.Identifier.ValueText, [.. chosen.Parameters.Select(p => new BaseParameter(p.Type?.ToString() ?? "object", p.Identifier.ValueText))]);
            }
        }

        return result;
    }

    private static string Text(UsingDirectiveSyntax directive) => directive.WithoutTrivia().NormalizeWhitespace().ToFullString();

    /// <summary><c>using Csd;</c> and anything else rooted at the diagram namespace: <c>using static Csd.X;</c>, <c>using P = Csd.Position;</c>.</summary>
    private static bool IsCsd(UsingDirectiveSyntax directive)
    {
        var name = directive.NamespaceOrType?.ToString().Replace("global::", "", StringComparison.Ordinal) ?? "";
        return name == "Csd" || name.StartsWith("Csd.", StringComparison.Ordinal);
    }

    private static void Collect(SyntaxList<MemberDeclarationSyntax> members, string ns, IReadOnlyList<string> namespaceUsings, List<TopLevel> types)
    {
        foreach (var member in members)
        {
            switch (member)
            {
                case BaseNamespaceDeclarationSyntax nested:
                    var inner = namespaceUsings.Concat(nested.Usings.Where(u => !IsCsd(u)).Select(Text)).ToList();
                    Collect(nested.Members, ns.Length == 0 ? nested.Name.ToString() : ns + "." + nested.Name, inner, types);
                    break;
                case BaseTypeDeclarationSyntax type:
                    types.Add(new TopLevel(ns, type.Identifier.ValueText, (type as TypeDeclarationSyntax)?.TypeParameterList?.Parameters.Count ?? 0, type, namespaceUsings));
                    break;
                case DelegateDeclarationSyntax @delegate:
                    types.Add(new TopLevel(ns, @delegate.Identifier.ValueText, @delegate.TypeParameterList?.Parameters.Count ?? 0, @delegate, namespaceUsings));
                    break;
            }
        }
    }

    private static string TypeParameters(MemberDeclarationSyntax declaration) =>
        string.Join(",", ((declaration as TypeDeclarationSyntax)?.TypeParameterList ?? (declaration as DelegateDeclarationSyntax)?.TypeParameterList)!.Parameters.Select(p => p.Identifier.ValueText));

    private static string Write(List<string> globalUsings, List<string> usings, string ns, List<string> namespaceUsings, List<MemberDeclarationSyntax> declarations)
    {
        var text = new System.Text.StringBuilder();
        var all = usings.ToList();
        var body = string.Join("\n\n", declarations.Select(d => d.NormalizeWhitespace("    ", "\n").ToFullString().Trim('\n')));
        if (body.Contains("throw new NotImplementedException", StringComparison.Ordinal) && !all.Contains("using System;") && !globalUsings.Contains("global using System;") && !namespaceUsings.Contains("using System;"))
        {
            all.Insert(0, "using System;");
        }

        // Global usings first (CS8915), then the file's usings; a namespace block's usings after `namespace X;`, where they mean the same.
        AppendBlock(text, [.. globalUsings, .. all]);
        if (ns.Length > 0)
        {
            text.Append("namespace ").Append(ns).Append(";\n\n");
        }

        AppendBlock(text, namespaceUsings);
        return text.Append(body).Append('\n').ToString();
    }

    private static void AppendBlock(System.Text.StringBuilder text, IReadOnlyList<string> lines)
    {
        foreach (var line in lines)
        {
            text.Append(line).Append('\n');
        }

        if (lines.Count > 0)
        {
            text.Append('\n');
        }
    }

    /// <summary>
    /// csd-syntax 3.5: a record whose only members are one constructor and its <c>init</c> properties (same names, types and
    /// order; <c>set</c> for a non-readonly record struct), all public and without doc comments, written in positional form.
    /// </summary>
    private static MemberDeclarationSyntax Positional(MemberDeclarationSyntax declaration)
    {
        if (declaration is not RecordDeclarationSyntax { ParameterList: null, BaseList: null } record
            || record.Members.OfType<ConstructorDeclarationSyntax>().ToList() is not [{ Body: null, ExpressionBody: null } constructor]
            || !constructor.Modifiers.Any(SyntaxKind.PublicKeyword)
            || constructor.AttributeLists.Count > 0
            || constructor.GetLeadingTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia)))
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

    /// <summary>Gives body-less members a throwing body (csd-syntax 6.3 steps 2–3).</summary>
    private sealed class Skeleton(Dictionary<string, IReadOnlyList<BaseParameter>> baseConstructors) : CSharpSyntaxRewriter
    {
        private static readonly BlockSyntax Throwing = Block(ParseStatement("throw new NotImplementedException();"));
        private static readonly ArrowExpressionClauseSyntax ThrowingArrow = ArrowExpressionClause(ParseExpression("throw new NotImplementedException()"));

        public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
        {
            var visited = (MethodDeclarationSyntax)base.VisitMethodDeclaration(node)!;

            // A partial method with an access modifier needs an implementation part; the skeleton has one part, so it drops `partial`.
            if (visited.Modifiers.Any(SyntaxKind.PartialKeyword) && visited.Body is null && visited.ExpressionBody is null
                && visited.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword) || m.IsKind(SyntaxKind.PrivateKeyword) || m.IsKind(SyntaxKind.ProtectedKeyword) || m.IsKind(SyntaxKind.InternalKeyword)))
            {
                visited = visited.WithModifiers(TokenList(visited.Modifiers.Where(m => !m.IsKind(SyntaxKind.PartialKeyword))));
            }

            return NeedsBody(node, visited.Body, visited.ExpressionBody, visited.Modifiers) ? visited.WithBody(Throwing).WithSemicolonToken(default) : visited;
        }

        /// <summary>A class whose base (declared in the file) needs arguments and that declares no constructor gets one (D-203).</summary>
        public override SyntaxNode? VisitClassDeclaration(ClassDeclarationSyntax node) => WithConstructor(node, (TypeDeclarationSyntax)base.VisitClassDeclaration(node)!);

        public override SyntaxNode? VisitRecordDeclaration(RecordDeclarationSyntax node) => WithConstructor(node, (TypeDeclarationSyntax)base.VisitRecordDeclaration(node)!);

        private TypeDeclarationSyntax WithConstructor(TypeDeclarationSyntax node, TypeDeclarationSyntax visited) =>
            node.ParameterList is not null || node.Members.Any(m => m is ConstructorDeclarationSyntax c && !c.Modifiers.Any(SyntaxKind.StaticKeyword))
                || node.Modifiers.Any(SyntaxKind.StaticKeyword) || BaseCall(node, []) is not { } call
                ? visited
                : visited.WithMembers(visited.Members.Insert(0, ConstructorDeclaration(node.Identifier.WithoutTrivia())
                    .WithModifiers(TokenList(Token(node.Modifiers.Any(SyntaxKind.AbstractKeyword) ? SyntaxKind.ProtectedKeyword : SyntaxKind.PublicKeyword)))
                    .WithInitializer(call)
                    .WithBody(Throwing)));

        private ConstructorInitializerSyntax? BaseCall(TypeDeclarationSyntax type, SeparatedSyntaxList<ParameterSyntax> own) =>
            type is ClassDeclarationSyntax or RecordDeclarationSyntax
            && type.BaseList?.Types is [var first, ..]
            && first.Type is IdentifierNameSyntax or QualifiedNameSyntax
            && baseConstructors.TryGetValue(Simple((NameSyntax)first.Type), out var parameters)
                ? ConstructorInitializer(SyntaxKind.BaseConstructorInitializer, ArgumentList(SeparatedList(parameters.Select(p => Argument(ParseExpression(
                    // A parameter of the same name and type is passed on: `: base(name)`; otherwise `default(T)!`.
                    own.Any(o => o.Identifier.ValueText == p.Name && o.Type?.ToString() == p.Type && o.Modifiers.Count == 0) ? p.Name : $"default({p.Type})!"))))))
                : null;

        public override SyntaxNode? VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
        {
            var visited = (ConstructorDeclarationSyntax)base.VisitConstructorDeclaration(node)!;
            if (!NeedsBody(node, visited.Body, visited.ExpressionBody, visited.Modifiers))
            {
                return visited;
            }

            if (visited.Initializer is null && !visited.Modifiers.Any(SyntaxKind.StaticKeyword)
                && node.Parent is TypeDeclarationSyntax type && BaseCall(type, visited.ParameterList.Parameters) is { } call)
            {
                visited = visited.WithParameterList(visited.ParameterList.WithTrailingTrivia()).WithInitializer(call);
            }

            return visited.WithBody(Throwing).WithSemicolonToken(default);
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

        /// <summary>Interface members need one only when static, private or sealed (and not abstract).</summary>
        private static bool NeedsBody(MemberDeclarationSyntax original, BlockSyntax? body, ArrowExpressionClauseSyntax? arrow, SyntaxTokenList modifiers) =>
            body is null && arrow is null
            && (original.Parent is not InterfaceDeclarationSyntax || modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword) || m.IsKind(SyntaxKind.PrivateKeyword) || m.IsKind(SyntaxKind.SealedKeyword)))
            && !modifiers.Any(SyntaxKind.AbstractKeyword) && !modifiers.Any(SyntaxKind.ExternKeyword) && !modifiers.Any(SyntaxKind.PartialKeyword);

    }
}

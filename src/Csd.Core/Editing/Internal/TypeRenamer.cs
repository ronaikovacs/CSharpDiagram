using System.Text.RegularExpressions;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Editing.Internal;

/// <summary>
/// <c>renameType</c> (diagram-contract 5.2, D-183): the declaration on every part, its constructors, and every reference in the file
/// that resolves to the type. References are found by resolving names as the Model does (<see cref="TypeResolver"/>), not by text.
/// </summary>
internal static partial class TypeRenamer
{
    private const string Suffix = "Attribute";

    public static string Rename(string text, CsdModel model, TypeDecl type, string name)
    {
        Check(model, type, name);
        var oldId = type.Id;
        var newId = NewId(type, name);
        var finder = new References(model);
        var changes = new List<TextChange>();
        var references = new List<int>();
        foreach (var part in type.Parts)
        {
            changes.Add(new TextChange(Identifier(part).Span, name));
            foreach (var member in part.ChildNodes())
            {
                if (member is ConstructorDeclarationSyntax ctor)
                {
                    changes.Add(new TextChange(ctor.Identifier.Span, name));
                }
                else if (member is DestructorDeclarationSyntax dtor)
                {
                    changes.Add(new TextChange(dtor.Identifier.Span, name));
                }
            }
        }

        var root = model.Tree.GetRoot();
        foreach (var node in root.DescendantNodes(descendIntoTrivia: true).OfType<SimpleNameSyntax>())
        {
            // `[Foo]` names `FooAttribute`; it is written without the suffix again when the new name has one.
            var shortForm = References.InAttributeName(node) && node.Identifier.ValueText + Suffix == type.Name;
            if ((node.Identifier.ValueText == type.Name || shortForm) && finder.Resolve(node) == oldId)
            {
                changes.Add(new TextChange(node.Identifier.Span, shortForm && name.EndsWith(Suffix, StringComparison.Ordinal) && name.Length > Suffix.Length ? name[..^Suffix.Length] : name));
                references.Add(node.Identifier.SpanStart);
            }
        }

        changes.AddRange(finder.StringNames(type.Name).Where(n => n.Id == oldId).Select(n => new TextChange(n.Span, name)));
        changes = [.. changes.DistinctBy(c => c.Span.Start).OrderBy(c => c.Span.Start)];
        var result = model.Tree.GetText().WithChanges(changes).ToString();
        CheckCapture(model, finder, type.Name, name, oldId, newId, changes, references, result);
        return result;
    }

    /// <summary>The checks before anything is written (D-183).</summary>
    private static void Check(CsdModel model, TypeDecl type, string name)
    {
        if (!TypeHandlers.IsTypeName(name))
        {
            throw EditFailure.Invalid($"'{name}' is not a valid type name.");
        }

        if (name == type.Name)
        {
            throw EditFailure.Invalid($"The type is already named '{name}'.");
        }

        if (model.Types.Any(t => t.Id != type.Id && t.ContainingTypeId == type.ContainingTypeId && t.Namespace == type.Namespace
            && t.Name == name && t.TypeParameters.Count == type.TypeParameters.Count))
        {
            var where = type.ContainingTypeId is { } outer ? $"type '{outer}'" : type.Namespace.Length == 0 ? "the global namespace" : $"namespace '{type.Namespace}'";
            throw EditFailure.Invalid($"A type named '{name}' already exists in {where}.");
        }

        if (type.ContainingTypeId is { } containing && model.FindType(containing) is { } outerType)
        {
            if (outerType.Name == name)
            {
                throw EditFailure.Invalid($"A nested type cannot have the name of its containing type '{name}'.");
            }

            if (outerType.Members.Any(m => m.Name == name))
            {
                throw EditFailure.Invalid($"'{outerType.Name}' already has a member named '{name}'.");
            }
        }

        // CS0542 (a member named like its type), CS0694 (a type parameter named like its type); constructors take the new name.
        if (type.Members.Any(m => m.Name == name && m.Kind != MemberKind.Constructor)
            || type.TypeParameters.Contains(name)
            || model.Types.Any(t => t.ContainingTypeId == type.Id && t.Name == name))
        {
            throw EditFailure.Invalid($"'{name}' is the name of a member, nested type or type parameter of '{type.Name}'.");
        }
    }

    /// <summary>
    /// D-183: the renamed references must resolve to the renamed type, and every other reference spelled like the new name must resolve
    /// to what it resolved to before (no name capture in either direction).
    /// </summary>
    private static void CheckCapture(CsdModel model, References before, string oldName, string newName, string oldId, string newId,
        IReadOnlyList<TextChange> changes, IReadOnlyList<int> references, string result)
    {
        var parsed = CsdParser.Parse(result);
        var after = new References(parsed);
        var root = parsed.Tree.GetRoot();
        int Map(int position) => position + changes.Where(c => c.Span.Start < position).Sum(c => c.NewText!.Length - c.Span.Length);
        string? Moved(string? id) => id is null ? null : id == oldId ? newId : id.StartsWith(oldId + ".", StringComparison.Ordinal) ? newId + id[oldId.Length..] : id;
        string? At(int position) => root.FindToken(position, findInsideTrivia: true).Parent is SimpleNameSyntax node ? after.Resolve(node) : null;

        foreach (var position in references)
        {
            if (At(Map(position)) != newId)
            {
                throw EditFailure.Invalid($"Renaming '{oldName}' to '{newName}' would change what a reference to it means.");
            }
        }

        var renamed = references.ToHashSet();
        var shortName = newName.EndsWith(Suffix, StringComparison.Ordinal) && newName.Length > Suffix.Length ? newName[..^Suffix.Length] : null;
        foreach (var node in model.Tree.GetRoot().DescendantNodes(descendIntoTrivia: true).OfType<SimpleNameSyntax>())
        {
            var spelled = node.Identifier.ValueText == newName || (shortName is not null && node.Identifier.ValueText == shortName && References.InAttributeName(node));
            if (spelled && !renamed.Contains(node.Identifier.SpanStart) && Moved(before.Resolve(node)) != At(Map(node.Identifier.SpanStart)))
            {
                throw EditFailure.Invalid($"Renaming '{oldName}' to '{newName}' would change what '{newName}' refers to elsewhere in the file.");
            }
        }

        // The same for type names in the string forms of diagram attributes.
        var strings = after.StringNames(newName).ToDictionary(n => n.Span.Start, n => n.Id);
        foreach (var (span, id) in before.StringNames(newName))
        {
            if (Moved(id) != strings.GetValueOrDefault(Map(span.Start)))
            {
                throw EditFailure.Invalid($"Renaming '{oldName}' to '{newName}' would change what '{newName}' refers to elsewhere in the file.");
            }
        }
    }

    private static string NewId(TypeDecl type, string name)
    {
        var arity = type.TypeParameters.Count == 0 ? "" : $"`{type.TypeParameters.Count}";
        var prefix = type.ContainingTypeId ?? type.Namespace;
        return prefix.Length == 0 ? name + arity : $"{prefix}.{name}{arity}";
    }

    internal static SyntaxToken Identifier(MemberDeclarationSyntax part) => part switch
    {
        BaseTypeDeclarationSyntax t => t.Identifier,
        DelegateDeclarationSyntax d => d.Identifier,
        _ => throw EditFailure.Invalid("The type's declaration cannot be renamed."),
    };

    /// <summary>Resolves names in the tree to declared types, as C# would in the scope where they are written.</summary>
    internal sealed class References(CsdModel model)
    {
        private readonly TypeResolver _resolver = new(model);

        private readonly Dictionary<SyntaxNode, TypeDecl> _parts = model.Types.SelectMany(t => t.Parts.Select(p => (Part: (SyntaxNode)p, Type: t)))
            .ToDictionary(p => p.Part, p => p.Type);

        /// <summary>The id of the declared type the name (with the qualifiers written before it) stands for, or null.</summary>
        public string? Resolve(SimpleNameSyntax node)
        {
            // Namespace names: in a namespace declaration and in a plain `using N;`.
            if (node.FirstAncestorOrSelf<BaseNamespaceDeclarationSyntax>() is { } ns && ns.Name.Span.Contains(node.Span)
                || node.FirstAncestorOrSelf<UsingDirectiveSyntax>() is { Alias: null } u && u.StaticKeyword.IsKind(SyntaxKind.None))
            {
                return null;
            }

            if (Qualifier(node) is not { } qualifier)
            {
                return null;
            }

            if (qualifier.Length == 0 && TypeParameters(node).Contains(node.Identifier.ValueText))
            {
                return null;
            }

            var context = Context(node);
            if (qualifier.Length == 0 && !SyntaxFacts.IsInNamespaceOrTypeContext(node)
                && (Locals(node).Contains(node.Identifier.ValueText) || (context is not null && Members(context).Contains(node.Identifier.ValueText))))
            {
                // In an expression a parameter, local or member of that name comes first.
                return null;
            }

            var arity = node is GenericNameSyntax generic ? generic.TypeArgumentList.Arguments.Count : 0;
            return Find(qualifier + node.Identifier.ValueText, arity, context, node)
                ?? (InAttributeName(node) ? Find(qualifier + node.Identifier.ValueText + Suffix, arity, context, node) : null);
        }

        /// <summary>True if the name stands for the type parameter <paramref name="name"/> of <paramref name="type"/>, in code or in its doc comments.</summary>
        public bool IsTypeParameterOf(SimpleNameSyntax node, string name, TypeDecl type)
        {
            if (node is not IdentifierNameSyntax || node.Identifier.ValueText != name || Declaring(node, name) is not { } declaring || !type.Parts.Contains(declaring))
            {
                return false;
            }

            if (node.Parent is XmlNameAttributeSyntax xml)
            {
                var tag = xml.Parent switch { XmlElementStartTagSyntax s => s.Name.ToString(), XmlEmptyElementSyntax e => e.Name.ToString(), _ => "" };
                return tag is "typeparam" or "typeparamref";
            }

            // In a cref, the arguments of the type it names (`Repository{T}.Add(T)`) are names of their own, for the whole cref.
            // Those in a parameter list (`Add(List{T})`) are real type arguments.
            return !(node.Ancestors().OfType<CrefSyntax>().LastOrDefault() is { } cref
                    && cref.DescendantNodes(n => n is not BaseCrefParameterListSyntax).OfType<TypeArgumentListSyntax>()
                        .Any(l => l.Arguments.Any(a => a is IdentifierNameSyntax i && i.Identifier.ValueText == name)))
                && IsTypeName(node);
        }

        /// <summary>True if the unqualified name could stand for a type here, and is not a type parameter declared further inside than <paramref name="type"/>.</summary>
        public bool IsTypeName(SimpleNameSyntax node, string name, TypeDecl type) =>
            node is IdentifierNameSyntax && node.Parent is not XmlNameAttributeSyntax && !DeclaresInside(node, name, type) && IsTypeName(node);

        /// <summary>True if a method or type around the node, inside <paramref name="type"/>, declares a type parameter of that name.</summary>
        public static bool DeclaresInside(SyntaxNode node, string name, TypeDecl type) =>
            node.Ancestors().TakeWhile(a => !type.Parts.Contains(a)).Any(a => Declared(a).Any(p => p.Identifier.ValueText == name));

        private bool IsTypeName(SimpleNameSyntax node) =>
            Qualifier(node) == "" && !InAttributeName(node) && node.Parent is not (NameColonSyntax or NameEqualsSyntax)
            && (SyntaxFacts.IsInNamespaceOrTypeContext(node) || node.Ancestors().Any(a => a is CrefSyntax)
                || !(Locals(node).Contains(node.Identifier.ValueText) || (Context(node) is { } context && Members(context).Contains(node.Identifier.ValueText))));

        /// <summary>The innermost type, method or delegate around the node that declares a type parameter of that name.</summary>
        private static SyntaxNode? Declaring(SyntaxNode node, string name) => node.Ancestors().FirstOrDefault(a => Declared(a).Any(p => p.Identifier.ValueText == name));

        private static SeparatedSyntaxList<TypeParameterSyntax> Declared(SyntaxNode node) => node switch
        {
            TypeDeclarationSyntax t => t.TypeParameterList?.Parameters ?? default,
            MethodDeclarationSyntax m => m.TypeParameterList?.Parameters ?? default,
            DelegateDeclarationSyntax d => d.TypeParameterList?.Parameters ?? default,
            LocalFunctionStatementSyntax f => f.TypeParameterList?.Parameters ?? default,
            _ => default,
        };

        /// <summary>The last name of an attribute's name (<c>Foo</c> in <c>[Ns.Foo(…)]</c>), which may stand for <c>FooAttribute</c>.</summary>
        public static bool InAttributeName(SimpleNameSyntax node) =>
            node.Parent is AttributeSyntax a ? a.Name == node : node.Parent is QualifiedNameSyntax q && q.Right == node && q.Parent is AttributeSyntax qa && qa.Name == q;

        /// <summary>Type parameters of the types, methods and delegates around the node.</summary>
        private static HashSet<string> TypeParameters(SyntaxNode node) =>
            node.Ancestors().SelectMany(a => Declared(a)).Select(p => p.Identifier.ValueText).ToHashSet(StringComparer.Ordinal);

        /// <summary>
        /// Every <paramref name="name"/> in the string forms of type-level diagram attributes (<c>From("T")</c>, <c>Draw("Ns.T&lt;U&gt;", …)</c>),
        /// with the id of the declared type it stands for (null if none).
        /// </summary>
        public IEnumerable<(TextSpan Span, string? Id)> StringNames(string name)
        {
            foreach (var attribute in model.Tree.GetRoot().DescendantNodes().OfType<AttributeSyntax>())
            {
                var written = attribute.Name.ToString();
                var simple = written[(written.LastIndexOf('.') + 1)..];
                if (simple is not ("From" or "To" or "Draw" or "FromAttribute" or "ToAttribute" or "DrawAttribute")
                    || attribute.ArgumentList?.Arguments.FirstOrDefault()?.Expression is not LiteralExpressionSyntax { Token: var token } literal
                    || !literal.IsKind(SyntaxKind.StringLiteralExpression))
                {
                    continue;
                }

                var content = token.ValueText;
                if (token.Text != $"\"{content}\"")
                {
                    continue; // verbatim, raw or with escapes: positions in the value would not match the text
                }

                foreach (Match match in Identifiers().Matches(content))
                {
                    if (match.Value != name)
                    {
                        continue;
                    }

                    var qualifier = Regex.Match(content[..match.Index], @"(?:[A-Za-z_][A-Za-z0-9_]*\.)*$").Value;
                    var arity = Arity(content[(match.Index + match.Length)..]);
                    yield return (new TextSpan(token.SpanStart + 1 + match.Index, match.Length), Find(qualifier + name, arity, Context(attribute), attribute));
                }
            }
        }

        private string? Find(string written, int arity, TypeDecl? context, SyntaxNode node)
        {
            if (written.Contains('`', StringComparison.Ordinal) && arity > 0)
            {
                // A generic qualifier (`O`1.I`) makes the resolver take the name as an id: the arity goes into the name.
                (written, arity) = ($"{written}`{arity}", 0);
            }

            var args = Enumerable.Range(0, arity).Select(_ => new TypeRef("object", [], false, 0, "object")).ToList();
            var reference = new TypeRef(written, args, false, 0, written);
            if (context is not null)
            {
                return _resolver.Resolve(reference, context);
            }

            // Outside any type (usings, file-level attributes): the enclosing namespaces, innermost first.
            var suffix = arity == 0 ? "" : $"`{arity}";
            if (written.StartsWith("global::", StringComparison.Ordinal))
            {
                return _resolver.Find(written["global::".Length..] + suffix)?.Id;
            }

            var ns = string.Join(".", node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(n => n.Name.ToString()));
            for (; ; ns = ns.Contains('.', StringComparison.Ordinal) ? ns[..ns.LastIndexOf('.')] : "")
            {
                if (_resolver.Find((ns.Length == 0 ? "" : ns + ".") + written + suffix) is { } found)
                {
                    return found.Id;
                }

                if (ns.Length == 0)
                {
                    return null;
                }
            }
        }

        /// <summary>The innermost declared type around the node.</summary>
        private TypeDecl? Context(SyntaxNode node)
        {
            for (var current = node.Parent; current is not null; current = current.Parent is { } parent ? parent : (current as IStructuredTriviaSyntax)?.ParentTrivia.Token.Parent)
            {
                if (_parts.TryGetValue(current, out var type))
                {
                    return type;
                }
            }

            return null;
        }

        private readonly Dictionary<SyntaxNode, HashSet<string>> _locals = [];

        /// <summary>Parameters and locals declared in the member (or lambda) the node is in; scopes inside it are not told apart.</summary>
        private HashSet<string> Locals(SyntaxNode node)
        {
            var scope = node.Ancestors().FirstOrDefault(a => a is BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax);
            if (scope is null)
            {
                return [];
            }

            if (_locals.TryGetValue(scope, out var cached))
            {
                return cached;
            }

            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var declared in scope.DescendantNodes())
            {
                var identifier = declared switch
                {
                    ParameterSyntax p => p.Identifier,
                    VariableDeclaratorSyntax v => v.Identifier,
                    SingleVariableDesignationSyntax d => d.Identifier,
                    ForEachStatementSyntax f => f.Identifier,
                    CatchDeclarationSyntax c => c.Identifier,
                    _ => default,
                };
                if (identifier.ValueText.Length > 0)
                {
                    names.Add(identifier.ValueText);
                }
            }

            _locals[scope] = names;
            return names;
        }

        private HashSet<string> Members(TypeDecl type)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (var t = type; t is not null; t = t.ContainingTypeId is { } outer ? _resolver.Find(outer) : null)
            {
                names.UnionWith(t.Members.Where(m => m.Kind != MemberKind.Constructor).Select(m => m.Name));
            }

            return names;
        }

        /// <summary>The dotted names written before <paramref name="node"/> (<c>Shop.Data.</c>, <c>global::</c>), or null when they are not plain names.</summary>
        private static string? Qualifier(SimpleNameSyntax node)
        {
            var left = node.Parent switch
            {
                QualifiedNameSyntax q when q.Right == node => q.Left,
                MemberAccessExpressionSyntax m when m.Name == node && m.IsKind(SyntaxKind.SimpleMemberAccessExpression) => m.Expression,
                QualifiedCrefSyntax c when c.Member is NameMemberCrefSyntax member && member.Name == node => c.Container,
                AliasQualifiedNameSyntax a when a.Name == node => a.Alias,
                _ => null,
            };
            if (left is null)
            {
                return "";
            }

            if (node.Parent is AliasQualifiedNameSyntax)
            {
                return left is IdentifierNameSyntax { Identifier.ValueText: "global" } ? "global::" : null;
            }

            return Dotted(left) is { } dotted ? dotted + "." : null;
        }

        private static string? Dotted(SyntaxNode node) => node switch
        {
            GenericNameSyntax g => $"{g.Identifier.ValueText}`{g.Arity}",
            SimpleNameSyntax s => s.Identifier.ValueText,
            QualifiedNameSyntax q => Dotted(q.Left) is { } l && Dotted(q.Right) is { } r ? $"{l}.{r}" : null,
            AliasQualifiedNameSyntax { Alias.Identifier.ValueText: "global" } a => Dotted(a.Name) is { } n ? "global::" + n : null,
            MemberAccessExpressionSyntax m when m.IsKind(SyntaxKind.SimpleMemberAccessExpression) => Dotted(m.Expression) is { } l ? $"{l}.{m.Name.Identifier.ValueText}" : null,
            _ => null,
        };

        /// <summary>The number of type arguments in a string that starts right after a name: <c>&lt;A, B&lt;C&gt;&gt;…</c> is 2.</summary>
        private static int Arity(string rest)
        {
            rest = rest.TrimStart();
            if (!rest.StartsWith('<'))
            {
                return 0;
            }

            var (depth, arity) = (0, 1);
            foreach (var c in rest)
            {
                depth += c switch { '<' => 1, '>' => -1, _ => 0 };
                if (depth == 0)
                {
                    break;
                }

                arity += c == ',' && depth == 1 ? 1 : 0;
            }

            return arity;
        }
    }

    [GeneratedRegex(@"[A-Za-z_][A-Za-z0-9_]*")]
    private static partial Regex Identifiers();
}

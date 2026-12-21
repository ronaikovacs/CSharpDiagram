using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Csd.VisualStudio.Code;

/// <summary>What a piece of .csd text is, in C#'s own terms (ADR 0014).</summary>
public enum CsdColour
{
    Keyword,
    String,
    Comment,
    Number,
    Class,
    Interface,
    Enum,
    Struct,
    Delegate,
    TypeParameter,
    Method,
    Property,
    Field,
    Event,
    EnumMember,
    Parameter,
    Local,
    Namespace,
}

public readonly record struct ColourSpan(int Start, int Length, CsdColour Colour);

/// <summary>
/// Colours a .csd with Roslyn's compiler API (ADR 0014). The text is compiled in memory together with stubs for every
/// attribute and type it uses but does not declare (generated here, never written to the file), so names get their meaning.
/// </summary>
public static class RoslynColouring
{
    private static readonly CSharpParseOptions Parse = new(LanguageVersion.Preview);

    private static readonly MetadataReference[] References =
    [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(Uri).Assembly.Location),
    ];

    /// <summary>The colours of <paramref name="text"/>; never throws (half-typed text is just less coloured, or not at all).</summary>
    public static List<ColourSpan> Classify(string text)
    {
        try
        {
            return ClassifyUnsafe(text);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return [];
        }
    }

    private static List<ColourSpan> ClassifyUnsafe(string text)
    {
        var tree = CSharpSyntaxTree.ParseText(text, Parse);
        var first = Compile([tree]);
        var stubs = Stubs.For(tree, first.GetSemanticModel(tree));
        var compilation = stubs.Length == 0 ? first : Compile([tree, CSharpSyntaxTree.ParseText(stubs, Parse)]);
        var model = compilation.GetSemanticModel(tree);

        var spans = new List<ColourSpan>();
        var root = tree.GetRoot();
        foreach (var trivia in root.DescendantTrivia(descendIntoTrivia: false))
        {
            if (trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
                or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia)
            {
                spans.Add(new(trivia.FullSpan.Start, trivia.FullSpan.Length, CsdColour.Comment));
            }
        }

        foreach (var token in root.DescendantTokens())
        {
            if (Colour(token, model) is { } colour && token.Span.Length > 0)
            {
                spans.Add(new(token.SpanStart, token.Span.Length, colour));
            }
        }

        spans.Sort((a, b) => a.Start.CompareTo(b.Start));
        return spans;
    }

    private static CSharpCompilation Compile(SyntaxTree[] trees) =>
        CSharpCompilation.Create("csd", trees, References, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    private static CsdColour? Colour(SyntaxToken token, SemanticModel model)
    {
        var kind = token.Kind();
        if (kind is SyntaxKind.StringLiteralToken or SyntaxKind.CharacterLiteralToken or SyntaxKind.InterpolatedStringStartToken
            or SyntaxKind.InterpolatedVerbatimStringStartToken or SyntaxKind.InterpolatedStringEndToken or SyntaxKind.InterpolatedStringTextToken or SyntaxKind.SingleLineRawStringLiteralToken
            or SyntaxKind.MultiLineRawStringLiteralToken or SyntaxKind.InterpolatedSingleLineRawStringStartToken
            or SyntaxKind.InterpolatedMultiLineRawStringStartToken or SyntaxKind.InterpolatedRawStringEndToken
            or SyntaxKind.Utf8StringLiteralToken or SyntaxKind.Utf8SingleLineRawStringLiteralToken or SyntaxKind.Utf8MultiLineRawStringLiteralToken)
        {
            return CsdColour.String;
        }

        if (kind == SyntaxKind.NumericLiteralToken)
        {
            return CsdColour.Number;
        }

        if (SyntaxFacts.IsKeywordKind(kind))
        {
            return CsdColour.Keyword;
        }

        if (kind != SyntaxKind.IdentifierToken)
        {
            return null;
        }

        var parent = token.Parent;
        if (parent is null)
        {
            return null;
        }

        // Contextual keywords that stay identifiers in the tree.
        if (parent is IdentifierNameSyntax { IsVar: true } || token.ValueText is "nameof" && parent.Parent is InvocationExpressionSyntax && model.GetSymbolInfo(parent).Symbol is null)
        {
            return CsdColour.Keyword;
        }

        var declared = model.GetDeclaredSymbol(parent);
        var symbol = declared is not null && Declares(parent, token) ? declared : Referenced(parent, model);
        return symbol is null ? null : FromSymbol(symbol);
    }

    private static bool Declares(SyntaxNode node, SyntaxToken token) => node switch
    {
        BaseTypeDeclarationSyntax t => t.Identifier == token,
        DelegateDeclarationSyntax d => d.Identifier == token,
        MethodDeclarationSyntax m => m.Identifier == token,
        ConstructorDeclarationSyntax c => c.Identifier == token,
        DestructorDeclarationSyntax d => d.Identifier == token,
        PropertyDeclarationSyntax p => p.Identifier == token,
        EventDeclarationSyntax e => e.Identifier == token,
        VariableDeclaratorSyntax v => v.Identifier == token,
        EnumMemberDeclarationSyntax e => e.Identifier == token,
        ParameterSyntax p => p.Identifier == token,
        TypeParameterSyntax t => t.Identifier == token,
        LocalFunctionStatementSyntax l => l.Identifier == token,
        ForEachStatementSyntax f => f.Identifier == token,
        CatchDeclarationSyntax c => c.Identifier == token,
        SingleVariableDesignationSyntax d => d.Identifier == token,
        _ => false,
    };

    private static ISymbol? Referenced(SyntaxNode node, SemanticModel model)
    {
        if (node is not SimpleNameSyntax)
        {
            return null;
        }

        var info = model.GetSymbolInfo(node);
        if ((info.Symbol ?? info.CandidateSymbols.FirstOrDefault()) is { } symbol)
        {
            return symbol;
        }

        return model.GetTypeInfo(node).Type is { TypeKind: not TypeKind.Error } type ? type : null;
    }

    private static CsdColour? FromSymbol(ISymbol symbol) => symbol switch
    {
        IAliasSymbol a => FromSymbol(a.Target),
        IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.StaticConstructor or MethodKind.Destructor } m => FromSymbol(m.ContainingType),
        IMethodSymbol => CsdColour.Method,
        INamedTypeSymbol t => t.TypeKind switch
        {
            TypeKind.Interface => CsdColour.Interface,
            TypeKind.Enum => CsdColour.Enum,
            TypeKind.Struct => CsdColour.Struct,
            TypeKind.Delegate => CsdColour.Delegate,
            TypeKind.Error => null,
            _ => CsdColour.Class,
        },
        ITypeParameterSymbol => CsdColour.TypeParameter,
        IPropertySymbol => CsdColour.Property,
        IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum } => CsdColour.EnumMember,
        IFieldSymbol => CsdColour.Field,
        IEventSymbol => CsdColour.Event,
        IParameterSymbol => CsdColour.Parameter,
        ILocalSymbol or IRangeVariableSymbol => CsdColour.Local,
        INamespaceSymbol => CsdColour.Namespace,
        _ => null,
    };

    /// <summary>In-memory declarations for what the .csd uses but does not declare: attributes, types, and enums used as <c>X.Y</c>.</summary>
    private static class Stubs
    {
        public static string For(SyntaxTree tree, SemanticModel model)
        {
            var attributes = new Dictionary<string, (int Arity, HashSet<string> Named)>(StringComparer.Ordinal);
            var types = new HashSet<(string Name, int Arity)>();
            var enums = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                switch (node)
                {
                    case AttributeSyntax a when Unresolved(a.Name, model):
                        var (name, arity) = Name(a.Name);
                        name = name.EndsWith("Attribute", StringComparison.Ordinal) ? name.Substring(0, name.Length - 9) : name;
                        if (!attributes.TryGetValue(name, out var entry))
                        {
                            attributes[name] = entry = (arity, new HashSet<string>(StringComparer.Ordinal));
                        }

                        foreach (var arg in a.ArgumentList?.Arguments ?? default)
                        {
                            if (arg.NameEquals is { } named)
                            {
                                entry.Named.Add(named.Name.Identifier.ValueText);
                            }
                        }

                        break;
                    case MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax left } access when Unresolved(left, model):
                        if (!enums.TryGetValue(left.Identifier.ValueText, out var members))
                        {
                            enums[left.Identifier.ValueText] = members = new HashSet<string>(StringComparer.Ordinal);
                        }

                        members.Add(access.Name.Identifier.ValueText);
                        break;
                    case SimpleNameSyntax n when n.Parent is not AttributeSyntax && !(n.Parent is MemberAccessExpressionSyntax m && m.Expression == n)
                        && InTypePosition(n) && Unresolved(n, model):
                        types.Add(Name(n));
                        break;
                }
            }

            var code = new System.Text.StringBuilder("global using Csd;\nglobal using Csd.Generated;\nnamespace Csd\n{\n");
            foreach (var pair in attributes)
            {
                code.Append($"    [System.AttributeUsage(System.AttributeTargets.All, AllowMultiple = true)] public class {pair.Key}Attribute{Parameters(pair.Value.Arity)} : System.Attribute\n    {{\n        public {pair.Key}Attribute(params object[] args) {{ }}\n");
                // (an attribute name never needs '@': the "Attribute" suffix makes it no keyword)
                foreach (var named in pair.Value.Named)
                {
                    code.Append($"        public object {Escape(named)} {{ get; set; }}\n");
                }

                code.Append("    }\n");
            }

            code.Append("}\nnamespace Csd.Generated\n{\n");
            // A name used as X.Y becomes an enum, also when it is used as a type (an enum is one), unless it is generic.
            foreach (var pair in enums.Where(p => !types.Any(t => t.Name == p.Key && t.Arity > 0)))
            {
                code.Append($"    internal enum {Escape(pair.Key)} {{ {string.Join(", ", pair.Value.Select(Escape))} }}\n");
            }

            // One stub per name and arity, so Foo and Foo<T> both resolve.
            foreach (var (name, arity) in types.Where(t => t.Arity > 0 || !enums.ContainsKey(t.Name)))
            {
                code.Append($"    internal class {Escape(name)}{Parameters(arity)} {{ }}\n");
            }

            return attributes.Count + types.Count + enums.Count == 0 ? "" : code.Append("}\n").ToString();
        }

        /// <summary><c>@class</c> stays <c>@class</c> in the stubs.</summary>
        private static string Escape(string name) => SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? "@" + name : name;

        private static bool Unresolved(SyntaxNode name, SemanticModel model)
        {
            var info = model.GetSymbolInfo(name);
            return info.Symbol is null && info.CandidateSymbols.IsEmpty && model.GetTypeInfo(name).Type is null or { TypeKind: TypeKind.Error };
        }

        private static bool InTypePosition(SimpleNameSyntax n) => SyntaxFacts.IsInTypeOnlyContext(n) || n.Parent is ObjectCreationExpressionSyntax or BaseTypeSyntax or TypeArgumentListSyntax || (n.Parent is QualifiedNameSyntax q && q.Right == n);

        private static (string Name, int Arity) Name(NameSyntax name) => name switch
        {
            GenericNameSyntax g => (g.Identifier.ValueText, g.TypeArgumentList.Arguments.Count),
            QualifiedNameSyntax q => Name(q.Right),
            AliasQualifiedNameSyntax a => Name(a.Name),
            SimpleNameSyntax s => (s.Identifier.ValueText, 0),
            _ => (name.ToString(), 0),
        };

        private static string Parameters(int arity) => arity == 0 ? "" : "<" + string.Join(", ", Enumerable.Range(1, arity).Select(i => "T" + i)) + ">";
    }
}

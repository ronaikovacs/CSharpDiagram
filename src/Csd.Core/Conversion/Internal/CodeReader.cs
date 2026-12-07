using Csd.Core.Contracts;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Diagnostic = Csd.Core.Contracts.Diagnostic;

namespace Csd.Core.Conversion.Internal;

/// <summary>A type found in the code: all its partial declarations (parts), in file order.</summary>
internal sealed class CodeType(string id, string ns, MemberDeclarationSyntax first)
{
    /// <summary>The element id (diagram-contract 3.2): qualified name, generic arity as <c>`n</c>.</summary>
    public string Id { get; } = id;

    /// <summary>The namespace; empty for the global namespace.</summary>
    public string Namespace { get; } = ns;

    /// <summary>The declarations: <see cref="BaseTypeDeclarationSyntax"/> or one <see cref="DelegateDeclarationSyntax"/>.</summary>
    public List<MemberDeclarationSyntax> Parts { get; } = [first];
}

/// <summary>The code read from the source files.</summary>
/// <param name="Usings">The using directives of all files, deduplicated, without <c>global</c>.</param>
/// <param name="Types">Top-level types in file order (files sorted by path); nested types stay inside their parts.</param>
/// <param name="Diagnostics">Source problems (CSD0200, CSD0201).</param>
internal sealed record CodeModel(IReadOnlyList<string> Usings, IReadOnlyList<CodeType> Types, IReadOnlyList<Diagnostic> Diagnostics);

/// <summary>Parses C# sources and merges partial types by id (csd-syntax 6.1 step 1).</summary>
internal static class CodeReader
{
    private static readonly CSharpParseOptions Options = new(LanguageVersion.Preview, DocumentationMode.Parse);

    public static CodeModel Read(IReadOnlyList<SourceFile> sources, CancellationToken cancellationToken)
    {
        var usings = new List<string>();
        var types = new List<CodeType>();
        var byId = new Dictionary<string, CodeType>(StringComparer.Ordinal);
        var diagnostics = new List<Diagnostic>();
        foreach (var source in sources.OrderBy(s => s.Path, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tree = CSharpSyntaxTree.ParseText(source.Text, Options, cancellationToken: cancellationToken);
            if (tree.GetDiagnostics(cancellationToken).Any(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error))
            {
                diagnostics.Add(ConversionDiagnostics.SyntaxErrors(source.Path));
            }

            var root = tree.GetCompilationUnitRoot(cancellationToken);
            AddUsings(usings, root.Usings);
            Walk(root.Members, "");

            void Walk(SyntaxList<MemberDeclarationSyntax> members, string ns)
            {
                foreach (var member in members)
                {
                    switch (member)
                    {
                        case BaseNamespaceDeclarationSyntax n:
                            AddUsings(usings, n.Usings);
                            Walk(n.Members, ns.Length == 0 ? Names.Clean(n.Name) : $"{ns}.{Names.Clean(n.Name)}");
                            break;
                        case BaseTypeDeclarationSyntax or DelegateDeclarationSyntax:
                            Add(member, ns);
                            break;
                    }
                }
            }

            void Add(MemberDeclarationSyntax declaration, string ns)
            {
                var name = Names.Of(declaration);
                var id = ns.Length == 0 ? name : $"{ns}.{name}";
                if (!byId.TryGetValue(id, out var existing))
                {
                    var type = new CodeType(id, ns, declaration);
                    byId.Add(id, type);
                    types.Add(type);
                }
                else if (Names.IsPartial(declaration) && Names.IsPartial(existing.Parts[0]))
                {
                    existing.Parts.Add(declaration);
                }
                else
                {
                    diagnostics.Add(ConversionDiagnostics.Duplicate(source.Path, id));
                }
            }
        }

        return new CodeModel(usings, types, diagnostics);
    }

    private static void AddUsings(List<string> usings, SyntaxList<UsingDirectiveSyntax> directives)
    {
        foreach (var directive in directives)
        {
            var text = directive.WithGlobalKeyword(default).WithoutTrivia().NormalizeWhitespace().ToFullString();
            if (!usings.Contains(text, StringComparer.Ordinal))
            {
                usings.Add(text);
            }
        }
    }
}

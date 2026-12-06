using System.Globalization;
using Csd.Core.Contracts;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using TypeKind = Csd.Core.Contracts.TypeKind;
using Microsoft.CodeAnalysis.Text;
using Diagnostic = Csd.Core.Contracts.Diagnostic;

namespace Csd.Core.Model.Internal;

/// <summary>Builds a <see cref="CsdModel"/> from text.</summary>
internal static class ModelBuilder
{
    private static readonly CSharpParseOptions Options =
        CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest).WithDocumentationMode(DocumentationMode.Parse);

    public static CsdModel Build(string text, CancellationToken cancellationToken)
    {
        var tree = CSharpSyntaxTree.ParseText(text, Options, cancellationToken: cancellationToken);
        var source = tree.GetText(cancellationToken);
        var root = tree.GetCompilationUnitRoot(cancellationToken);

        var collector = new TypeCollector(cancellationToken);
        collector.Visit(root);

        var diagnostics = new List<Diagnostic>(SyntaxErrors(tree, source));
        var types = collector.Parts
            .GroupBy(p => p.Id)
            .Select(g => MergeParts([.. g], source))
            .ToList();

        return new CsdModel(tree, FileSettings.Empty, collector.Usings, types, diagnostics);
    }

    /// <summary>Only the parser's errors; semantic diagnostics (CS0501, CS8968, …) are never computed (csd-syntax 3.2).</summary>
    private static IEnumerable<Diagnostic> SyntaxErrors(SyntaxTree tree, SourceText source) =>
        tree.GetDiagnostics()
            .Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error)
            .Select(d => new Diagnostic(
                Text.ToRange(source, d.Location.SourceSpan),
                Contracts.DiagnosticSeverity.Error,
                d.Id,
                d.GetMessage(CultureInfo.InvariantCulture)));

    private static TypeDecl MergeParts(IReadOnlyList<TypePart> parts, SourceText source)
    {
        var first = parts[0];
        var syntax = parts.Select(p => p.Syntax).ToList();
        var modifiers = syntax.Select(s => s.Modifiers).ToList();
        var fallback = first.ContainingTypeId is null ? Visibility.Internal : Visibility.Private;
        var visibility = modifiers.Select(Declarations.VisibilityOf).FirstOrDefault(v => v is not null) ?? fallback;
        var kind = Declarations.KindOf(first.Syntax);

        return new TypeDecl(
            first.Id,
            Declarations.NameOf(first.Syntax),
            first.Namespace,
            first.ContainingTypeId,
            kind,
            visibility,
            modifiers.Any(m => m.Any(SyntaxKind.AbstractKeyword)),
            modifiers.Any(m => m.Any(SyntaxKind.StaticKeyword)),
            modifiers.Any(m => m.Any(SyntaxKind.SealedKeyword)),
            modifiers.Any(m => m.Any(SyntaxKind.PartialKeyword)),
            syntax.Select(Declarations.TypeParametersOf).FirstOrDefault(p => p is not null)?.Parameters
                .Select(p => p.Identifier.ValueText).ToList() ?? [],
            [.. syntax.SelectMany(s => Declarations.Constraints(Declarations.ConstraintsOf(s)))],
            kind == TypeKind.Enum ? [] : BaseTypes(syntax),
            [],
            [],
            syntax.Select(DocComments.Summary).FirstOrDefault(d => d is not null),
            Text.ToRange(source, first.Syntax.Span),
            syntax);
    }

    private static List<TypeRef> BaseTypes(IEnumerable<MemberDeclarationSyntax> parts)
    {
        var result = new List<TypeRef>();
        foreach (var baseType in parts.OfType<BaseTypeDeclarationSyntax>().SelectMany(p => p.BaseList?.Types ?? default))
        {
            var reference = TypeRefParser.Parse(baseType.Type);
            if (!result.Any(r => r.Text == reference.Text))
            {
                result.Add(reference);
            }
        }

        return result;
    }
}

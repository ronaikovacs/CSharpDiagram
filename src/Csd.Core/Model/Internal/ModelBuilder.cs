using System.Globalization;
using Csd.Core.Contracts;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Diagnostic = Csd.Core.Contracts.Diagnostic;
using TypeKind = Csd.Core.Contracts.TypeKind;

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
        var typeNames = collector.Parts.Select(p => Declarations.NameOf(p.Syntax)).ToHashSet(StringComparer.Ordinal);
        var attributes = new AttributeReader(collector.Usings, typeNames, source, diagnostics);
        var file = FileSettingsReader.Read(root, attributes);
        attributes.Format = file.Format;
        var types = collector.Parts
            .GroupBy(p => p.Id)
            .Select(g => MergeParts([.. g], source, attributes, diagnostics))
            .ToList();

        var ordered = diagnostics.OrderBy(d => d.Range.Start.Line).ThenBy(d => d.Range.Start.Character).ToList();
        return new CsdModel(tree, file, collector.Usings, types, ordered);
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

    private static TypeDecl MergeParts(IReadOnlyList<TypePart> parts, SourceText source, AttributeReader attributes, List<Diagnostic> diagnostics)
    {
        var first = parts[0];
        var syntax = parts.Select(p => p.Syntax).ToList();
        var modifiers = syntax.Select(s => s.Modifiers).ToList();
        var visibility = modifiers.Select(Declarations.VisibilityOf).FirstOrDefault(v => v is not null) ?? first.DefaultVisibility;
        var kind = Declarations.KindOf(first.Syntax);
        var name = Declarations.NameOf(first.Syntax);

        return new TypeDecl(
            first.Id,
            name,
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
            Constraints(syntax),
            kind == TypeKind.Enum ? [] : BaseTypes(syntax),
            new MemberReader(first.Id, name, first.Namespace, kind, source, attributes, diagnostics).Read(syntax),
            TypeAttributes(syntax, first, attributes),
            syntax.Select(DocComments.Summary).FirstOrDefault(d => d is not null),
            Text.ToRange(source, first.Syntax.Span),
            syntax)
        {
            ConstraintTexts = syntax.SelectMany(s => Declarations.ConstraintsOf(s)).DistinctBy(c => c.Name.Identifier.ValueText)
                .ToDictionary(c => c.Name.Identifier.ValueText, Declarations.ConstraintText, StringComparer.Ordinal),
        };
    }

    private static List<DiagramAttribute> TypeAttributes(IEnumerable<MemberDeclarationSyntax> parts, TypePart first, AttributeReader reader)
    {
        var placement = first.ContainingTypeId is null ? AttributePlacement.Type : AttributePlacement.NestedType;
        var attributes = parts.SelectMany(s => reader.Read(s.AttributeLists, placement, first.Namespace)).ToList();
        reader.CheckElement(attributes);
        return attributes;
    }

    /// <summary>Constraints of all parts, merged per type parameter, duplicate types removed.</summary>
    private static List<TypeConstraint> Constraints(IEnumerable<MemberDeclarationSyntax> parts) =>
    [
        .. parts
            .SelectMany(s => Declarations.Constraints(Declarations.ConstraintsOf(s)))
            .GroupBy(c => c.TypeParameter)
            .Select(g => new TypeConstraint(g.Key, [.. g.SelectMany(c => c.Types).DistinctBy(t => t.Text)])),
    ];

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

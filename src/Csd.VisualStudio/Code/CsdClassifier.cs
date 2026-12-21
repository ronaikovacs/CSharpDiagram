using System.ComponentModel.Composition;
using Microsoft.VisualStudio.Language.StandardClassification;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;

namespace Csd.VisualStudio.Code;

/// <summary>The <c>csd</c> content type for .csd files (P-1, T-0136).</summary>
internal static class CsdContentType
{
    public const string Name = "csd";

    [Export]
    [Name(Name)]
    [BaseDefinition("code")]
    internal static ContentTypeDefinition? Definition { get; set; }

    [Export]
    [FileExtension(".csd")]
    [ContentType(Name)]
    internal static FileExtensionToContentTypeDefinition? FileExtension { get; set; }
}

[Export(typeof(IClassifierProvider))]
[ContentType(CsdContentType.Name)]
internal sealed class CsdClassifierProvider : IClassifierProvider
{
    [Import]
    internal IStandardClassificationService Standard { get; set; } = null!;

    [Import]
    internal IClassificationTypeRegistryService Registry { get; set; } = null!;

    public IClassifier GetClassifier(ITextBuffer textBuffer) =>
        textBuffer.Properties.GetOrCreateSingletonProperty(() => new CsdClassifier(textBuffer, Standard, Registry));
}

/// <summary>Colours the code view with <see cref="CsdTokenizer"/> in Visual Studio's own colours.</summary>
internal sealed class CsdClassifier : IClassifier
{
    private readonly Dictionary<CsdTokenKind, IClassificationType> types;
    // One immutable pair, swapped as a whole: the editor may ask from several threads.
    private Tokens? cache;

    public CsdClassifier(ITextBuffer buffer, IStandardClassificationService standard, IClassificationTypeRegistryService registry)
    {
        types = new()
        {
            [CsdTokenKind.Keyword] = standard.Keyword,
            [CsdTokenKind.String] = standard.StringLiteral,
            [CsdTokenKind.Comment] = standard.Comment,
            [CsdTokenKind.Number] = standard.NumberLiteral,
            // Roslyn's "class name" when C# is installed, else Visual Studio's type colour.
            [CsdTokenKind.Attribute] = registry.GetClassificationType("class name") ?? standard.SymbolReference,
            [CsdTokenKind.Type] = registry.GetClassificationType("class name") ?? standard.SymbolReference,
            // Roslyn's names when C# is installed; without it, plain identifiers.
            [CsdTokenKind.Method] = registry.GetClassificationType("method name") ?? standard.Identifier,
            [CsdTokenKind.EnumMember] = registry.GetClassificationType("enum member name") ?? standard.Identifier,
        };
        buffer.Changed += (_, e) =>
        {
            // A change can open or close a comment or string: everything after it may change colour.
            var start = e.Changes.Count > 0 ? e.Changes[0].NewPosition : 0;
            ClassificationChanged?.Invoke(this, new ClassificationChangedEventArgs(new SnapshotSpan(e.After, start, e.After.Length - start)));
        };
    }

    public event EventHandler<ClassificationChangedEventArgs>? ClassificationChanged;

    public IList<ClassificationSpan> GetClassificationSpans(SnapshotSpan span)
    {
        var current = cache;
        if (current is null || current.Snapshot != span.Snapshot)
        {
            current = new Tokens(span.Snapshot, CsdTokenizer.Tokenize(span.Snapshot.GetText()));
            cache = current;
        }

        var result = new List<ClassificationSpan>();
        var length = current.Snapshot.Length;
        foreach (var token in current.List)
        {
            if (token.Start >= span.End.Position)
            {
                break;
            }

            if (token.Start + token.Length > span.Start.Position && token.Start + token.Length <= length)
            {
                result.Add(new ClassificationSpan(new SnapshotSpan(current.Snapshot, token.Start, token.Length), types[token.Kind]));
            }
        }

        return result;
    }

    private sealed record Tokens(ITextSnapshot Snapshot, List<CsdToken> List);
}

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
    private ITextSnapshot? snapshot;
    private List<CsdToken> tokens = [];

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
        if (span.Snapshot != snapshot)
        {
            snapshot = span.Snapshot;
            tokens = CsdTokenizer.Tokenize(snapshot.GetText());
        }

        var result = new List<ClassificationSpan>();
        foreach (var token in tokens)
        {
            if (token.Start + token.Length > span.Start.Position && token.Start < span.End.Position)
            {
                result.Add(new ClassificationSpan(new SnapshotSpan(snapshot, token.Start, token.Length), types[token.Kind]));
            }
        }

        return result;
    }
}

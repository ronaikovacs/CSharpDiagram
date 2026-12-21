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

    public IClassifier GetClassifier(ITextBuffer textBuffer)
    {
        CsdClassifier.WarmUp();
        return textBuffer.Properties.GetOrCreateSingletonProperty(() => new CsdClassifier(textBuffer, Standard, Registry));
    }
}

/// <summary>
/// Colours the code view with <see cref="RoslynColouring"/> in Visual Studio's C# colours (ADR 0014, T-0140).
/// The first colouring loads and warms up Roslyn (about 0.6 s), so it runs in the background and the view is coloured when it is ready;
/// later ones take 10–20 ms and run when asked.
/// </summary>
internal sealed class CsdClassifier : IClassifier
{
    private readonly Dictionary<CsdColour, IClassificationType> types = [];
    /// <summary>Above this size every colouring runs in the background, so typing never waits for Roslyn.</summary>
    private const int BackgroundAbove = 50_000;

    private volatile Spans? cache;

    public CsdClassifier(ITextBuffer buffer, IStandardClassificationService standard, IClassificationTypeRegistryService registry)
    {
        IClassificationType Roslyn(string name, IClassificationType fallback) => registry.GetClassificationType(name) ?? fallback;
        types[CsdColour.Keyword] = standard.Keyword;
        types[CsdColour.String] = standard.StringLiteral;
        types[CsdColour.Comment] = standard.Comment;
        types[CsdColour.Number] = standard.NumberLiteral;
        types[CsdColour.Class] = Roslyn("class name", standard.SymbolReference);
        types[CsdColour.Interface] = Roslyn("interface name", standard.SymbolReference);
        types[CsdColour.Enum] = Roslyn("enum name", standard.SymbolReference);
        types[CsdColour.Struct] = Roslyn("struct name", standard.SymbolReference);
        types[CsdColour.Delegate] = Roslyn("delegate name", standard.SymbolReference);
        types[CsdColour.TypeParameter] = Roslyn("type parameter name", standard.SymbolReference);
        types[CsdColour.Method] = Roslyn("method name", standard.Identifier);
        types[CsdColour.Property] = Roslyn("property name", standard.Identifier);
        types[CsdColour.Field] = Roslyn("field name", standard.Identifier);
        types[CsdColour.Event] = Roslyn("event name", standard.Identifier);
        types[CsdColour.EnumMember] = Roslyn("enum member name", standard.Identifier);
        types[CsdColour.Parameter] = Roslyn("parameter name", standard.Identifier);
        types[CsdColour.Local] = Roslyn("local name", standard.Identifier);
        types[CsdColour.Namespace] = Roslyn("namespace name", standard.Identifier);
        buffer.Changed += (_, e) =>
        {
            // Meaning can change anywhere (a renamed type), so the whole text is coloured again.
            ClassificationChanged?.Invoke(this, new ClassificationChangedEventArgs(new SnapshotSpan(e.After, 0, e.After.Length)));
        };
    }

    public event EventHandler<ClassificationChangedEventArgs>? ClassificationChanged;

    /// <summary>The first (cold) colouring time goes to the CSD output pane.</summary>
    internal static Action<string>? Log { get; set; }

    /// <summary>Set once Roslyn has coloured anything in this process.</summary>
    private static volatile bool warm;
    private static int warming;

    private volatile ITextSnapshot? pending;

    /// <summary>Loads Roslyn in the background, so the first code view needs no wait (called when the package loads).</summary>
    /// <summary>Loads Roslyn once, in the background, when the first .csd opens (not at every solution open).</summary>
    internal static void WarmUp()
    {
        if (Interlocked.Exchange(ref warming, 1) == 1)
        {
            return;
        }

        _ = Task.Run(() =>
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        RoslynColouring.Classify("namespace N; [Csd.Hide] public enum E { A } public class C { public E M(int p) => E.A; }");
        warm = true;
        Log?.Invoke($"colouring ready in {watch.ElapsedMilliseconds} ms");
    });
    }

    public IList<ClassificationSpan> GetClassificationSpans(SnapshotSpan span)
    {
        var current = cache;
        if (current is null || current.Snapshot != span.Snapshot)
        {
            if (!warm || span.Snapshot.Length > BackgroundAbove)
            {
                ColourInBackground(span.Snapshot);
                // Meanwhile the last colours, moved along with the edits.
                return current is null ? [] : Map(current, span);
            }

            current = new Spans(span.Snapshot, RoslynColouring.Classify(span.Snapshot.GetText()));
            Keep(current);
        }

        return Map(current, span);
    }

    /// <summary>Keeps the newest colouring only: an editor request for an older snapshot never replaces a newer one.</summary>
    private void Keep(Spans spans)
    {
        var old = cache;
        if (old is null || old.Snapshot.Version.VersionNumber <= spans.Snapshot.Version.VersionNumber)
        {
            cache = spans;
        }
    }

    /// <summary>The colours inside <paramref name="span"/>; colours of an older snapshot are translated to the requested one.</summary>
    private List<ClassificationSpan> Map(Spans current, SnapshotSpan span)
    {
        var result = new List<ClassificationSpan>();
        var length = current.Snapshot.Length;
        var same = current.Snapshot == span.Snapshot;
        var wanted = same ? span : span.TranslateTo(current.Snapshot, SpanTrackingMode.EdgeInclusive);
        foreach (var token in current.List)
        {
            if (token.Start >= wanted.End.Position)
            {
                break;
            }

            if (token.Start + token.Length > wanted.Start.Position && token.Start + token.Length <= length)
            {
                var piece = new SnapshotSpan(current.Snapshot, token.Start, token.Length);
                result.Add(new ClassificationSpan(same ? piece : piece.TranslateTo(span.Snapshot, SpanTrackingMode.EdgeExclusive), types[token.Colour]));
            }
        }

        return result;
    }

    private void ColourInBackground(ITextSnapshot snapshot)
    {
        if (pending == snapshot)
        {
            return;
        }

        pending = snapshot;
        _ = Task.Run(() =>
        {
            var spans = new Spans(snapshot, RoslynColouring.Classify(snapshot.GetText()));
            warm = true;
            Keep(spans);

            // Asks the editor to colour again; it calls back with the current snapshot.
            ClassificationChanged?.Invoke(this, new ClassificationChangedEventArgs(new SnapshotSpan(snapshot, 0, snapshot.Length)));
        });
    }

    private sealed record Spans(ITextSnapshot Snapshot, List<ColourSpan> List);
}

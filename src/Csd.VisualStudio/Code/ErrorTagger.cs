using System.ComponentModel.Composition;
using System.Text.Json;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Adornments;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;

namespace Csd.VisualStudio.Code;

/// <summary>The engine's diagnostics of one buffer, kept on the buffer for the squiggles of the code view (T-0138).</summary>
internal sealed class BufferDiagnostics
{
    private List<(ITrackingSpan Span, string Type, string Message)> items = [];

    public event EventHandler? Changed;

    public static BufferDiagnostics For(ITextBuffer buffer) => buffer.Properties.GetOrCreateSingletonProperty(() => new BufferDiagnostics());

    public IReadOnlyList<(ITrackingSpan Span, string Type, string Message)> Items => items;

    /// <summary>Replaces the diagnostics with those of a <c>model</c> message; positions are taken on <paramref name="snapshot"/>.</summary>
    public void Update(ITextSnapshot snapshot, JsonElement diagnostics)
    {
        var next = new List<(ITrackingSpan, string, string)>();
        foreach (var d in diagnostics.ValueKind == JsonValueKind.Array ? diagnostics.EnumerateArray() : default)
        {
            if (!d.TryGetProperty("range", out var range) || Offset(snapshot, range, "start") is not { } start || Offset(snapshot, range, "end") is not { } end)
            {
                continue;
            }

            // An empty range (a missing ')' at a point) still gets one character to underline.
            var span = end > start ? Span.FromBounds(start, end) : PointSpan(snapshot, start);
            var severity = d.TryGetProperty("severity", out var s) ? s.GetString() : null;
            var type = severity == "error" ? PredefinedErrorTypeNames.SyntaxError : severity == "warning" ? PredefinedErrorTypeNames.Warning : PredefinedErrorTypeNames.Suggestion;
            var message = d.TryGetProperty("message", out var m) ? m.GetString() ?? "" : "";
            var code = d.TryGetProperty("code", out var c) ? c.GetString() : null;
            next.Add((snapshot.CreateTrackingSpan(span, SpanTrackingMode.EdgeExclusive), type, code is null ? message : $"{code}: {message}"));
        }

        items = next;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>One visible character for an empty range: the one before a line break or the end, so a missing ')' at a line end shows.</summary>
    private static Span PointSpan(ITextSnapshot snapshot, int at)
    {
        if (snapshot.Length == 0)
        {
            return new Span(0, 0);
        }

        if (at >= snapshot.Length || snapshot[at] is '\r' or '\n')
        {
            at = Math.Max(0, Math.Min(at, snapshot.Length) - 1);
        }

        return new Span(at, 1);
    }

    public void Clear()
    {
        items = [];
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static int? Offset(ITextSnapshot snapshot, JsonElement range, string name)
    {
        if (!range.TryGetProperty(name, out var p) || !p.TryGetProperty("line", out var l) || !p.TryGetProperty("character", out var ch)
            || !l.TryGetInt32(out var line) || !ch.TryGetInt32(out var character) || line < 0 || line >= snapshot.LineCount || character < 0)
        {
            return null;
        }

        var text = snapshot.GetLineFromLineNumber(line);
        return Math.Min(text.Start.Position + character, text.End.Position);
    }
}

[Export(typeof(IViewTaggerProvider))]
[ContentType(CsdContentType.Name)]
[TagType(typeof(IErrorTag))]
internal sealed class ErrorTaggerProvider : IViewTaggerProvider
{
    public ITagger<T>? CreateTagger<T>(ITextView textView, ITextBuffer buffer)
        where T : ITag =>
        textView.TextBuffer == buffer ? new ErrorTagger(buffer) as ITagger<T> : null;
}

/// <summary>Squiggles under the engine's diagnostics in the code view.</summary>
/// <remarks>The editor disposes a tagger with its view, which unsubscribes it from the buffer's diagnostics.</remarks>
internal sealed class ErrorTagger : ITagger<IErrorTag>, IDisposable
{
    private readonly ITextBuffer buffer;
    private readonly BufferDiagnostics diagnostics;

    public ErrorTagger(ITextBuffer buffer)
    {
        this.buffer = buffer;
        diagnostics = BufferDiagnostics.For(buffer);
        diagnostics.Changed += OnChanged;
    }

    public void Dispose() => diagnostics.Changed -= OnChanged;

    private void OnChanged(object? sender, EventArgs e)
    {
        var snapshot = buffer.CurrentSnapshot;
        TagsChanged?.Invoke(this, new SnapshotSpanEventArgs(new SnapshotSpan(snapshot, 0, snapshot.Length)));
    }

    public event EventHandler<SnapshotSpanEventArgs>? TagsChanged;

    public IEnumerable<ITagSpan<IErrorTag>> GetTags(NormalizedSnapshotSpanCollection spans)
    {
        if (spans.Count == 0)
        {
            yield break;
        }

        var snapshot = spans[0].Snapshot;
        foreach (var (span, type, message) in diagnostics.Items)
        {
            var current = span.GetSpan(snapshot);
            if (spans.IntersectsWith(new NormalizedSnapshotSpanCollection(current)) || (current.Length == 0 && spans.Any(s => s.Contains(current.Start))))
            {
                yield return new TagSpan<IErrorTag>(current, new ErrorTag(type, message));
            }
        }
    }
}

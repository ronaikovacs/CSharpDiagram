using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;
using Diagnostic = Csd.Core.Contracts.Diagnostic;

namespace Csd.Core.Editing.Internal;

/// <summary>One parse and one render of a text, with lookups by the ids the canvas sends.</summary>
internal sealed class EditContext
{
    private EditContext(string text, CsdModel model, DiagramResult diagram, EditSettings settings, TextMetrics metrics)
    {
        (Text, Model, Diagram, Settings, Metrics) = (text, model, diagram, settings, metrics);
    }

    public string Text { get; }

    public CsdModel Model { get; }

    public DiagramResult Diagram { get; }

    public EditSettings Settings { get; }

    public TextMetrics Metrics { get; }

    public static EditContext Create(string text, EditSettings settings, TextMetrics metrics, CancellationToken cancellationToken)
    {
        var model = CsdParser.Parse(text, cancellationToken);
        if (model.Types.Count == 0 && model.Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error))
        {
            throw new EditFailure(ErrorCodes.UnreadableText, "The text cannot be read; fix the syntax errors first.");
        }

        return new EditContext(text, model, DiagramBuilder.Build(model, metrics, cancellationToken), settings, metrics);
    }

    /// <summary>A drawn box and its type.</summary>
    public (Box Box, TypeDecl Type) Box(string id)
    {
        var box = Diagram.Model.Boxes.FirstOrDefault(b => b.Id == id) ?? throw EditFailure.Invalid($"Unknown box '{id}'.");
        return (box, Model.FindType(id)!);
    }

    /// <summary>The text's newline: the first line ending in the file, else the platform's.</summary>
    public string Newline => Text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : Text.Contains('\n', StringComparison.Ordinal) ? "\n" : Environment.NewLine;

    public IReadOnlyList<Diagnostic> Diagnostics => Model.Diagnostics;
}

using System.Text.Json;
using Csd.Core.Contracts;
using Range = Csd.Core.Contracts.Range;

namespace Csd.VisualStudio.Commands;

/// <summary>The engine requests of the diagram commands (EngineClient implements them).</summary>
public interface IDiagramEngine
{
    Task<ExportResult> ExportAsync(ExportParams parameters, CancellationToken cancellationToken);

    Task<JsonElement> RenderAsync(RenderParams parameters, CancellationToken cancellationToken);
}

/// <summary>Visual Studio as the diagram commands need it (Adapter; called on the UI thread).</summary>
public interface IDiagramUi
{
    OpenDocument? Document(string csdPath);

    /// <summary>The text metrics an open diagram view of the .csd reported, if any.</summary>
    TextMetrics? Metrics(string csdPath);

    string? SaveExport(string title, string defaultPath, string filterName, string extension);

    int? PickOne(string title, IReadOnlyList<PickItem> items);

    void WriteFile(string path, string text);

    void CopyToClipboard(string text);

    /// <summary>Opens the .csd as a diagram (or shows it) and selects the elements once its canvas is ready.</summary>
    void ShowInDiagram(string csdPath, IReadOnlyList<string> ids);

    void Info(string message);
}

/// <summary>
/// Export as SVG / Mermaid and Reveal in Diagram (ports of exportCommand.ts, svgExport.ts and reveal.ts, T-0144).
/// Visual Studio and the engine are behind ports, so the flows are tested without either.
/// </summary>
public sealed class DiagramCommands
{
    /// <summary>The defaults of diagram-contract 8, for an export when no canvas has reported its metrics (D-80).</summary>
    public static readonly TextMetrics DefaultExportMetrics = new("Consolas, 'Cascadia Mono', monospace", 11, 6.05, 16, 8);

    /// <summary>Metrics for finding an element; positions do not depend on them (as VS Code's LOOKUP_METRICS).</summary>
    public static readonly TextMetrics LookupMetrics = new("monospace", 11, 6.05, 16, 8);

    private readonly IDiagramEngine engine;
    private readonly IDiagramUi ui;

    public DiagramCommands(IDiagramEngine engine, IDiagramUi ui)
    {
        this.engine = engine;
        this.ui = ui;
    }

    /// <summary>The suggested file name: the diagram's name with <c>.svg</c> (D-82) or <c>.mmd</c> (D-198).</summary>
    public static string ExportName(string csdName, ExportFormat format) =>
        System.Text.RegularExpressions.Regex.Replace(csdName, @"\.csd\z", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase) + (format == ExportFormat.Svg ? ".svg" : ".mmd");

    /// <summary>Reveal in Diagram (D-56): the innermost box or member line whose source range contains the position, or <c>null</c>.</summary>
    public static string? ElementAt(DiagramModel model, Position position)
    {
        (string Id, Range Range)? best = null;
        void Consider(string id, Range range)
        {
            if (Contains(range, position) && (best is null || (Contains(best.Value.Range, range.Start) && Contains(best.Value.Range, range.End))))
            {
                best = (id, range);
            }
        }

        foreach (var box in model.Boxes)
        {
            Consider(box.Id, box.Source);
            foreach (var line in box.Compartments.SelectMany(c => c.Lines))
            {
                Consider(line.Id, line.Source);
            }
        }

        return best?.Id;
    }

    /// <summary>
    /// The diagram as SVG or Mermaid, from the open text (unsaved changes are exported as shown).
    /// Mermaid can also go to the clipboard (D-198).
    /// </summary>
    public async Task ExportAsync(string? csd, ExportFormat format)
    {
        if (csd is null)
        {
            ui.Info("CSD: open a diagram to export it.");
            return;
        }

        var text = ui.Document(csd)?.Text ?? File.ReadAllText(csd);
        var result = await engine.ExportAsync(new ExportParams(new Uri(csd).AbsoluteUri, text, ui.Metrics(csd) ?? DefaultExportMetrics, format), CancellationToken.None);
        var title = format == ExportFormat.Svg ? "Export as SVG" : "Export as Mermaid";
        if (format == ExportFormat.Mermaid)
        {
            var choice = ui.PickOne(title, [new PickItem("Save as .mmd file…", "", false), new PickItem("Copy to clipboard", "", false)]);
            if (choice is null)
            {
                return;
            }

            if (choice == 1)
            {
                ui.CopyToClipboard(result.Content);
                ui.Info("CSD: Mermaid diagram copied to the clipboard.");
                return;
            }
        }

        var target = ui.SaveExport(title, Path.Combine(Path.GetDirectoryName(csd)!, ExportName(Path.GetFileName(csd), format)), format == ExportFormat.Svg ? "SVG" : "Mermaid", format == ExportFormat.Svg ? "svg" : "mmd");
        if (target is null)
        {
            return;
        }

        ui.WriteFile(target, result.Content);
        ui.Info($"CSD: exported {Path.GetFileName(target)}.");
    }

    /// <summary>Reveal in Diagram (D-56): opens the .csd as a diagram and selects what the caret is in.</summary>
    public async Task RevealAsync(string csd, Position caret)
    {
        var document = ui.Document(csd);
        var text = document?.Text ?? File.ReadAllText(csd);
        var raw = await engine.RenderAsync(new RenderParams(new Uri(csd).AbsoluteUri, document?.Version ?? 0, text, LookupMetrics), CancellationToken.None);
        var model = raw.Deserialize<RenderResult>(ContractJson.Options)?.Model;
        var id = model is null ? null : ElementAt(model, caret);
        ui.ShowInDiagram(csd, id is null ? [] : [id]);
    }

    private static bool Before(Position a, Position b) => a.Line < b.Line || (a.Line == b.Line && a.Character <= b.Character);

    private static bool Contains(Range range, Position p) => Before(range.Start, p) && Before(p, range.End);
}

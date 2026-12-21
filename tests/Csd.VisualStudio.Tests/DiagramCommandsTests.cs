using System.Text.Json;
using Csd.Core.Contracts;
using Csd.VisualStudio.Commands;

namespace Csd.VisualStudio.Tests;

/// <summary>Export as SVG / Mermaid and Reveal in Diagram with Visual Studio and the engine faked (T-0144).</summary>
public sealed class DiagramCommandsTests : IDisposable
{
    private readonly TempFolder temp = new();
    private readonly FakeEngine engine = new();
    private readonly FakeUi ui = new();

    private DiagramCommands Commands => new(engine, ui);

    private string Csd => Path.Combine(temp.Path, "Shop.csd");

    private static DiagramModel GoldenModel =>
        JsonSerializer.Deserialize<RenderResult>(File.ReadAllText(Path.Combine(PackagingTests.RepoRootPath, "tests", "fixtures", "AbstractFactory.model.json")), ContractJson.Options)!.Model!;

    public void Dispose() => temp.Dispose();

    [Fact]
    public void Default_export_metrics_are_VS_Codes()
    {
        var ts = File.ReadAllText(Path.Combine(PackagingTests.RepoRootPath, "packages", "vscode", "src", "svgExport.ts"));
        var m = DiagramCommands.DefaultExportMetrics;
        Assert.Contains($"fontFamily: \"{m.FontFamily}\"", ts);
        Assert.Contains($"fontSize: {m.FontSize},", ts);
        Assert.Contains($"charWidth: {m.CharWidth.ToString(System.Globalization.CultureInfo.InvariantCulture)},", ts);
        Assert.Contains($"lineHeight: {m.LineHeight},", ts);
        Assert.Contains($"padding: {m.Padding},", ts);
    }

    [Fact]
    public void Lookup_metrics_are_VS_Codes()
    {
        var ts = File.ReadAllText(Path.Combine(PackagingTests.RepoRootPath, "packages", "vscode", "src", "problems.ts"));
        var m = DiagramCommands.LookupMetrics;
        Assert.Contains($"LOOKUP_METRICS: TextMetrics = {{ fontFamily: \"{m.FontFamily}\", fontSize: {m.FontSize}, charWidth: {m.CharWidth.ToString(System.Globalization.CultureInfo.InvariantCulture)}, lineHeight: {m.LineHeight}, padding: {m.Padding} }}", ts);
    }

    [Fact]
    public async Task Reveal_of_a_closed_file_reads_it_and_a_broken_one_selects_nothing()
    {
        File.WriteAllText(Csd, "on disk");

        await Commands.RevealAsync(Csd, new Position(3, 1));

        Assert.Equal(("on disk", 0), (engine.Render!.Text, engine.Render.DocumentVersion));
        Assert.Empty(ui.Shown!.Value.Ids);
    }

    [Theory]
    [InlineData("Shop.csd", ExportFormat.Svg, "Shop.svg")]
    [InlineData("Shop.CSD", ExportFormat.Mermaid, "Shop.mmd")]
    [InlineData("a.csd.csd", ExportFormat.Svg, "a.csd.svg")]
    public void Suggests_the_diagrams_name(string csd, ExportFormat format, string expected) => Assert.Equal(expected, DiagramCommands.ExportName(csd, format));

    [Fact]
    public async Task Svg_export_uses_the_open_text_and_the_canvas_metrics()
    {
        var metrics = new TextMetrics("Cascadia Mono", 12, 7, 17, 8);
        ui.Documents[Csd] = new OpenDocument("unsaved", 2);
        ui.CanvasMetrics = metrics;
        ui.SaveAnswer = Path.Combine(temp.Path, "out.svg");

        await Commands.ExportAsync(Csd, ExportFormat.Svg);

        Assert.Equal(new ExportParams(new Uri(Csd).AbsoluteUri, "unsaved", metrics, ExportFormat.Svg), engine.Export);
        Assert.Equal((Path.Combine(temp.Path, "Shop.svg"), "SVG", "svg"), ui.SaveDefault);
        Assert.Equal((ui.SaveAnswer, "<svg/>"), ui.Written);
        Assert.Equal([$"CSD: exported {ui.SaveAnswer}."], ui.Infos);
    }

    [Fact]
    public async Task Export_of_a_closed_diagram_reads_the_file_with_the_default_metrics()
    {
        File.WriteAllText(Csd, "on disk");

        await Commands.ExportAsync(Csd, ExportFormat.Svg);

        Assert.Equal(("on disk", DiagramCommands.DefaultExportMetrics), (engine.Export!.Text, engine.Export.Metrics));
        Assert.Null(ui.Written);
    }

    [Fact]
    public async Task Mermaid_goes_to_the_clipboard_or_a_file()
    {
        ui.Documents[Csd] = new OpenDocument("text", 1);
        ui.PickAnswer = 1;
        await Commands.ExportAsync(Csd, ExportFormat.Mermaid);
        Assert.Equal("<svg/>", ui.Clipboard);
        Assert.Equal(ExportFormat.Mermaid, engine.Export!.Format);
        Assert.Equal(["CSD: Mermaid diagram copied to the clipboard."], ui.Infos);

        ui.PickAnswer = 0;
        ui.SaveAnswer = Path.Combine(temp.Path, "Shop.mmd");
        await Commands.ExportAsync(Csd, ExportFormat.Mermaid);
        Assert.Equal((Path.Combine(temp.Path, "Shop.mmd"), "Mermaid", "mmd"), ui.SaveDefault);
        Assert.NotNull(ui.Written);

        ui.PickAnswer = null;
        ui.Written = null;
        await Commands.ExportAsync(Csd, ExportFormat.Mermaid);
        Assert.Null(ui.Written);
    }

    [Fact]
    public async Task Export_without_a_diagram_says_so()
    {
        await Commands.ExportAsync(null, ExportFormat.Svg);

        Assert.Null(engine.Export);
        Assert.Equal(["CSD: open a diagram to export it."], ui.Infos);
    }

    [Fact]
    public void A_member_line_wins_over_its_box_and_outside_every_type_is_nothing()
    {
        var model = GoldenModel;
        var box = model.Boxes.First(b => b.Compartments.Any(c => c.Lines.Count > 0));
        var line = box.Compartments.SelectMany(c => c.Lines).First();

        Assert.Equal(line.Id, DiagramCommands.ElementAt(model, line.Source.Start));
        Assert.Equal(box.Id, DiagramCommands.ElementAt(model, box.Source.Start));
        Assert.Null(DiagramCommands.ElementAt(model, new Position(0, 0)));
    }

    [Fact]
    public async Task Reveal_selects_what_the_caret_is_in()
    {
        var model = GoldenModel;
        var box = model.Boxes[0];
        ui.Documents[Csd] = new OpenDocument("text", 5);
        engine.Model = model;

        await Commands.RevealAsync(Csd, box.Source.Start);

        Assert.Equal(Csd, ui.Shown!.Value.Path);
        Assert.Equal([box.Id], ui.Shown.Value.Ids);
        Assert.Equal((5, DiagramCommands.LookupMetrics), (engine.Render!.DocumentVersion, engine.Render.Metrics));
    }

    [Fact]
    public async Task Reveal_outside_every_type_still_opens_the_diagram()
    {
        ui.Documents[Csd] = new OpenDocument("text", 5);
        engine.Model = GoldenModel;

        await Commands.RevealAsync(Csd, new Position(0, 0));

        Assert.Empty(ui.Shown!.Value.Ids);
    }

    private sealed class FakeEngine : IDiagramEngine
    {
        public ExportParams? Export { get; private set; }

        public RenderParams? Render { get; private set; }

        public DiagramModel? Model { get; set; }

        public Task<ExportResult> ExportAsync(ExportParams parameters, CancellationToken cancellationToken)
        {
            Export = parameters;
            return Task.FromResult(new ExportResult("<svg/>"));
        }

        public Task<JsonElement> RenderAsync(RenderParams parameters, CancellationToken cancellationToken)
        {
            Render = parameters;
            return Task.FromResult(JsonSerializer.SerializeToElement(new RenderResult(parameters.DocumentVersion, [], Model), ContractJson.Options));
        }
    }

    private sealed class FakeUi : IDiagramUi
    {
        public Dictionary<string, OpenDocument> Documents { get; } = new(StringComparer.OrdinalIgnoreCase);

        public TextMetrics? CanvasMetrics { get; set; }

        public string? SaveAnswer { get; set; }

        public (string, string, string)? SaveDefault { get; private set; }

        public int? PickAnswer { get; set; }

        public (string, string)? Written { get; set; }

        public string? Clipboard { get; private set; }

        public (string Path, IReadOnlyList<string> Ids)? Shown { get; private set; }

        public List<string> Infos { get; } = [];

        public OpenDocument? Document(string csdPath) => Documents.TryGetValue(csdPath, out var d) ? d : null;

        public TextMetrics? Metrics(string csdPath) => CanvasMetrics;

        public string? SaveExport(string title, string defaultPath, string filterName, string extension)
        {
            SaveDefault = (defaultPath, filterName, extension);
            return SaveAnswer;
        }

        public int? PickOne(string title, IReadOnlyList<PickItem> items) => PickAnswer;

        public void WriteFile(string path, string text) => Written = (path, text);

        public void CopyToClipboard(string text) => Clipboard = text;

        public void ShowInDiagram(string csdPath, IReadOnlyList<string> ids) => Shown = (csdPath, ids);

        public void Info(string message) => Infos.Add(message);
    }
}

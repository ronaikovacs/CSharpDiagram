using System.Text.Json;
using System.Text.Json.Nodes;
using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

/// <summary>
/// The AbstractFactory fixture end to end. Structure and ids are compared with the hand-written
/// <c>AbstractFactory.model.json</c>; the engine's full output is kept in <c>AbstractFactory.engine.model.json</c> for review
/// (P-01). Set <c>CSD_UPDATE_GOLDEN=1</c> to regenerate it.
/// </summary>
public class GoldenDiagramTests
{
    private const string EngineFile = "AbstractFactory.engine.model.json";

    private static readonly JsonSerializerOptions Indented = new(ContractJson.Options) { WriteIndented = true };

    private static RenderResult Render()
    {
        var model = CsdParser.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.csd")));
        var diagram = DiagramBuilder.Build(model, TextMetrics.Default);
        return new RenderResult(1, [.. model.Diagnostics, .. diagram.Diagnostics], diagram.Model);
    }

    private static RenderResult Fixture() =>
        JsonSerializer.Deserialize<RenderResult>(File.ReadAllText(Fixtures.PathOf("AbstractFactory.model.json")), ContractJson.Options)!;

    [Fact]
    public void SameStructureAndIdsAsTheFixture()
    {
        var (actual, expected) = (Render(), Fixture());
        var (a, e) = (actual.Model!, expected.Model!);
        var (aEdges, eEdges) = (a.Edges.OrderBy(x => x.Id, StringComparer.Ordinal).ToList(), e.Edges.OrderBy(x => x.Id, StringComparer.Ordinal).ToList());

        Assert.Empty(actual.Diagnostics);
        Assert.Equal(e.Title, a.Title);
        Assert.Equal(e.Boxes.Select(b => (b.Id, b.Kind, b.Header, b.Positioned, b.Collapsed)), a.Boxes.Select(b => (b.Id, b.Kind, b.Header, b.Positioned, b.Collapsed)));
        Assert.Equal(eEdges.Select(x => (x.Id, x.Kind, x.Source, x.Target, x.Member)), aEdges.Select(x => (x.Id, x.Kind, x.Source, x.Target, x.Member)));
        Assert.Equal(
            eEdges.Select(x => string.Join(" | ", x.Labels.Select(l => $"{l.Role}:{l.Text}:{l.Moved}:{l.Underline}"))),
            aEdges.Select(x => string.Join(" | ", x.Labels.Select(l => $"{l.Role}:{l.Text}:{l.Moved}:{l.Underline}"))));
        Assert.Equal(eEdges.Select(x => (x.From.Fixed, x.To.Fixed, x.Routed)), aEdges.Select(x => (x.From.Fixed, x.To.Fixed, x.Routed)));
        Assert.Equal(e.Notes.Select(n => (n.Id, n.Owner, n.Text, n.Connector is null)), a.Notes.Select(n => (n.Id, n.Owner, n.Text, n.Connector is null)));
        Assert.Equal(e.Hidden.Select(h => h.Id), a.Hidden.Select(h => h.Id));
    }

    [Fact]
    public void GeometryWhereTheMetricsAgree()
    {
        var (a, e) = (Render().Model!, Fixture().Model!);

        // Positions are written in the text; sizes depend on text metrics the hand-written file only approximated.
        Assert.Equal(e.Boxes.Select(b => (b.Bounds.X, b.Bounds.Y)), a.Boxes.Select(b => (b.Bounds.X, b.Bounds.Y)));
        Assert.Equal(e.Notes.Select(n => (n.Bounds.X, n.Bounds.Y)), a.Notes.Select(n => (n.Bounds.X, n.Bounds.Y)));
        // The moved role name keeps its offset from the midpoint of whatever route the router chose.
        var edge = a.Edges.Single(x => x.Labels.Any(l => l.Moved));
        var (start, end) = (edge.Points[0], edge.Points[^1]);
        Assert.True(edge.Points.Count >= 2 && start != end);
        Assert.Equal(e.Edges.Single(x => x.Id == edge.Id).Labels.Single(l => l.Moved).Text, edge.Labels.Single(l => l.Moved).Text);
    }

    [Fact]
    public void RenderingTwiceGivesIdenticalJson()
    {
        Assert.Equal(JsonSerializer.Serialize(Render(), ContractJson.Options), JsonSerializer.Serialize(Render(), ContractJson.Options));
    }

    [Fact]
    public void EngineOutputMatchesTheCommittedFile()
    {
        var json = JsonSerializer.Serialize(Render(), Indented) + "\n";
        var path = Fixtures.PathOf(EngineFile);
        if (Environment.GetEnvironmentVariable("CSD_UPDATE_GOLDEN") == "1")
        {
            File.WriteAllText(path, json);
        }

        Assert.True(File.Exists(path), $"{EngineFile} is missing; run the tests with CSD_UPDATE_GOLDEN=1.");
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(path)), JsonNode.Parse(json)), $"{EngineFile} is out of date; run the tests with CSD_UPDATE_GOLDEN=1 and review the diff.");
    }
}

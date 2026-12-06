using System.Text.Json;
using System.Text.Json.Nodes;
using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

/// <summary>
/// The AbstractFactory fixture end to end: the engine's output is the golden file <c>AbstractFactory.model.json</c> (P-01,
/// it replaced the hand-written one). Set <c>CSD_UPDATE_GOLDEN=1</c> to regenerate it, then review the diff.
/// </summary>
public class GoldenDiagramTests
{
    private const string EngineFile = "AbstractFactory.model.json";

    private static readonly JsonSerializerOptions Indented = new(ContractJson.Options) { WriteIndented = true };

    private static RenderResult Render()
    {
        var model = CsdParser.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.csd")));
        var diagram = DiagramBuilder.Build(model, TextMetrics.Default);
        return new RenderResult(1, [.. model.Diagnostics, .. diagram.Diagnostics], diagram.Model);
    }

    [Fact]
    public void TheFixtureRendersWithoutDiagnostics()
    {
        Assert.Empty(Render().Diagnostics);
    }

    // Checks that do not depend on the golden file, so regenerating it cannot hide a regression.

    [Fact]
    public void TheFixtureHasItsBoxesAndEdges()
    {
        var model = Render().Model!;

        Assert.Equal(12, model.Boxes.Count);
        Assert.Equal(
            [("aggregation", 1), ("association", 1), ("dependency", 4), ("realization", 6)],
            model.Edges.GroupBy(e => e.Kind.ToString().ToLowerInvariant()).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => (g.Key, g.Count())));
        Assert.Equal(3, model.Notes.Count);
    }

    [Fact]
    public void BoxesAndNotesSitWhereTheTextPutsThem()
    {
        var source = CsdParser.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.csd")));
        var model = Render().Model!;

        foreach (var type in source.Types)
        {
            var box = model.Boxes.Single(b => b.Id == type.Id);
            if (type.Attributes.OfType<DiagramAttribute.Position>().SingleOrDefault() is { } position)
            {
                Assert.Equal((position.X, position.Y), ((int)box.Bounds.X, (int)box.Bounds.Y));
            }

            foreach (var (note, i) in type.Attributes.OfType<DiagramAttribute.Note>().Select((n, i) => (n, i)))
            {
                var placed = model.Notes.Single(n => n.Id == $"note:{type.Id}#{i}");
                Assert.Equal((box.Bounds.X + note.X, box.Bounds.Y + note.Y), (placed.Bounds.X, placed.Bounds.Y));
                Assert.Equal(note.Text, placed.Text);
            }
        }
    }

    [Fact]
    public void TheMovedRoleNameAndTheDrawEndAreKept()
    {
        var model = Render().Model!;

        Assert.Single(model.Edges.SelectMany(e => e.Labels), l => l.Moved);
        // The aggregation's Draw(20, 760) path ends at (930, 20) and stays a point of the line (diagram-contract 4.2).
        var aggregation = model.Edges.Single(e => e.Kind == EdgeKind.Aggregation);
        Assert.Contains(aggregation.Points, p => p.X == 930 && p.Y == 20);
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

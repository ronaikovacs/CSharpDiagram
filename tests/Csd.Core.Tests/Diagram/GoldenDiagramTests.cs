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

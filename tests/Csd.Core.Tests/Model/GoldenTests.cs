using System.Text.Json;
using System.Text.RegularExpressions;
using Csd.Core.Contracts;
using Csd.Core.Model;

namespace Csd.Core.Tests.Model;

/// <summary>The spec examples parse into the expected model (T-0018).</summary>
public partial class GoldenTests
{
    private static CsdModel ParseFile(string path) => CsdParser.Parse(File.ReadAllText(path));

    [Fact]
    public void ExampleAndFixtureAreTheSameText()
    {
        var example = File.ReadAllText(Path.Combine(Fixtures.RepositoryRoot, "examples", "AbstractFactory", "AbstractFactory.csd"));

        Assert.Equal(example.ReplaceLineEndings(), File.ReadAllText(Fixtures.PathOf("AbstractFactory.csd")).ReplaceLineEndings());
    }

    [Fact]
    public void AbstractFactoryHasNoDiagnostics()
    {
        var model = ParseFile(Fixtures.PathOf("AbstractFactory.csd"));

        Assert.Empty(model.Diagnostics);
        Assert.Equal(12, model.Types.Count);
        Assert.Equal("Abstract Factory", model.File.Title);
        Assert.Equal("0.1", model.File.Version);
        Assert.Equal(["Examples.AbstractFactory.*"], model.File.Include);
    }

    [Theory]
    [InlineData("AbstractFactory")]
    [InlineData("UmlDiagrams")]
    [InlineData("ProductCatalog")]
    public void ExamplesOpenWithoutWarnings(string name)
    {
        var model = ParseFile(Path.Combine(Fixtures.RepositoryRoot, "examples", name, name + ".csd"));

        Assert.Empty(Csd.Core.Diagram.DiagramBuilder.Build(model, TextMetrics.Default).Diagnostics);
    }

    [Fact]
    public void FixtureBoxesMatchTypes()
    {
        var model = ParseFile(Fixtures.PathOf("AbstractFactory.csd"));
        using var json = JsonDocument.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.model.json")));

        var boxes = json.RootElement.GetProperty("model").GetProperty("boxes").EnumerateArray().ToList();
        Assert.Equal(boxes.Select(b => b.GetProperty("id").GetString()).Order(), model.Types.Select(t => t.Id).Order());
        foreach (var box in boxes)
        {
            var type = model.FindType(box.GetProperty("id").GetString()!)!;
            Assert.Equal(RangeOf(box), type.Source);
            var bounds = box.GetProperty("bounds");
            var position = type.Attributes.OfType<DiagramAttribute.Position>().SingleOrDefault();
            Assert.Equal(box.GetProperty("positioned").GetBoolean(), position is not null);
            if (position is not null)
            {
                Assert.Equal((bounds.GetProperty("x").GetDouble(), bounds.GetProperty("y").GetDouble()), ((double)position.X, (double)position.Y));
            }

            Assert.Equal(box.GetProperty("sized").GetBoolean(), type.Attributes.OfType<DiagramAttribute.Size>().Any());
            if (box.TryGetProperty("doc", out var doc))
            {
                Assert.Equal(doc.GetString(), type.Doc);
            }
        }
    }

    [Fact]
    public void FixtureMemberLinesMatchMembers()
    {
        var model = ParseFile(Fixtures.PathOf("AbstractFactory.csd"));
        using var json = JsonDocument.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.model.json")));
        var members = model.Types.SelectMany(t => t.Members).ToDictionary(m => m.Id);

        var lines = json.RootElement.GetProperty("model").GetProperty("boxes").EnumerateArray()
            .SelectMany(b => b.GetProperty("compartments").EnumerateArray())
            .SelectMany(c => c.GetProperty("lines").EnumerateArray())
            .ToList();
        Assert.NotEmpty(lines);
        foreach (var line in lines)
        {
            var id = line.GetProperty("id").GetString()!;
            Assert.True(members.TryGetValue(id, out var member), $"No member {id}");
            Assert.Equal(RangeOf(line), member.Source);
        }
    }

    [Fact]
    public void FixtureMemberEdgesMatchMembers()
    {
        var model = ParseFile(Fixtures.PathOf("AbstractFactory.csd"));
        using var json = JsonDocument.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.model.json")));
        var memberIds = model.Types.SelectMany(t => t.Members).Select(m => m.Id).ToHashSet();

        var members = json.RootElement.GetProperty("model").GetProperty("edges").EnumerateArray()
            .Where(e => e.TryGetProperty("member", out _))
            .Select(e => e.GetProperty("member").GetString()!)
            .ToList();
        Assert.Equal(2, members.Count);
        Assert.All(members, id => Assert.Contains(id, memberIds));
    }

    public static TheoryData<int> SpecBlocks()
    {
        var data = new TheoryData<int>();
        for (var i = 0; i < CodeBlocks().Count; i++)
        {
            data.Add(i);
        }

        return data;
    }

    /// <summary>Diagnostics expected in the code blocks of csd-syntax.md, by block index. Empty: every block is expected to be clean.</summary>
    private static readonly Dictionary<int, string[]> ExpectedInBlock = new()
    {
    };

    [Theory]
    [MemberData(nameof(SpecBlocks))]
    public void SpecCodeBlocksParse(int index)
    {
        // "{ ... }" stands for an omitted body in the spec; it is not part of the format.
        var block = CodeBlocks()[index].Replace("{ ... }", "{ }", StringComparison.Ordinal);
        var text = block.Contains("using Csd;", StringComparison.Ordinal) ? block : "using Csd;\n" + block;

        var model = CsdParser.Parse(text);

        Assert.DoesNotContain(model.Diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal(ExpectedInBlock.GetValueOrDefault(index, []), model.Diagnostics.Select(d => d.Code));
    }

    private static List<string> CodeBlocks() =>
        [.. CodeBlock().Matches(File.ReadAllText(Path.Combine(Fixtures.RepositoryRoot, "docs", "csd-syntax.md")).ReplaceLineEndings("\n"))
            .Select(m => m.Groups[1].Value)];

    private static Csd.Core.Contracts.Range RangeOf(JsonElement element) =>
        JsonSerializer.Deserialize<Csd.Core.Contracts.Range>(element.GetProperty("source").GetRawText(), ContractJson.Options)!;

    [GeneratedRegex("```csharp\n(.*?)```", RegexOptions.Singleline)]
    private static partial Regex CodeBlock();
}

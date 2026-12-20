using System.Text.Json;
using System.Text.Json.Nodes;
using Csd.Core.Contracts;

namespace Csd.VisualStudio.Tests;

public sealed class ContractTests
{
    public static IEnumerable<object[]> Models() => Directory.EnumerateFiles(Fixtures(), "*.json", SearchOption.AllDirectories)
        .Where(f => Path.GetFileName(f).Contains("model")).Select(f => new object[] { f.Substring(Fixtures().Length + 1) });

    [Theory]
    [MemberData(nameof(Models))]
    public void Model_survives_a_round_trip(string file)
    {
        var text = File.ReadAllText(Path.Combine(Fixtures(), file));
        var model = JsonSerializer.Deserialize<RenderResult>(text, ContractJson.Options)!;
        Assert.NotEmpty(model.Model!.Boxes);
        Assert.Equal([], Differences("$", JsonNode.Parse(text), JsonNode.Parse(JsonSerializer.Serialize(model, ContractJson.Options))).Take(5));
    }

    [Fact]
    public void Canvas_message_with_an_edit_is_read()
    {
        var message = JsonSerializer.Deserialize<CanvasMessage>("""{"type":"edit","documentVersion":3,"edit":{"kind":"moveBox","box":"A","x":1,"y":2}}""", ContractJson.Options);
        var edit = Assert.IsType<EditMessage>(message);
        var move = Assert.IsType<MoveBoxEdit>(edit.Edit);
        Assert.Equal(3, edit.DocumentVersion);
        Assert.Equal("A", move.Box);
    }

    private static IEnumerable<string> Differences(string path, JsonNode? a, JsonNode? b) => (a, b) switch
    {
        (JsonObject x, JsonObject y) => x.Select(p => p.Key).Union(y.Select(p => p.Key)).SelectMany(k => Differences($"{path}.{k}", x[k], y[k])),
        (JsonArray x, JsonArray y) when x.Count == y.Count => x.SelectMany((n, i) => Differences($"{path}[{i}]", n, y[i])),
        // .NET Framework writes doubles with other last digits (82.55 as 82.549999999999997).
        (JsonValue x, JsonValue y) when x.TryGetValue(out double m) && y.TryGetValue(out double n) && Math.Abs(m - n) < 1e-9 => [],
        _ => JsonNode.DeepEquals(a, b) ? [] : [$"{path}: {a?.ToJsonString()} / {b?.ToJsonString()}"],
    };

    private static string Fixtures()
    {
        var dir = AppDomain.CurrentDomain.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "tests", "fixtures")))
        {
            dir = Path.GetDirectoryName(dir)!;
        }

        return Path.Combine(dir, "tests", "fixtures");
    }
}

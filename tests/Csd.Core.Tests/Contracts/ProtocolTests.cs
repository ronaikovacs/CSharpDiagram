using System.Text.Json;
using System.Text.Json.Nodes;
using Csd.Core.Contracts;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Tests.Contracts;

public class ProtocolTests
{
    private const string MetricsJson =
        """{"fontFamily":"Consolas, 'Cascadia Mono', monospace","fontSize":11,"charWidth":6.05,"lineHeight":16,"padding":8}""";

    private static void AssertJson(string expected, string actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)), $"Expected {expected}\nActual   {actual}");

    private static void AssertRoundTrip(Type type, object value, string expected)
    {
        var json = JsonSerializer.Serialize(value, type, ContractJson.Options);
        AssertJson(expected, json);

        var read = JsonSerializer.Deserialize(expected, type, ContractJson.Options)!;
        AssertJson(expected, JsonSerializer.Serialize(read, type, ContractJson.Options));
    }

    public static TheoryData<Type, object, string> RpcCases() => new()
    {
        { typeof(InitializeParams), new InitializeParams("0.1", "vscode"), """{"protocolVersion":"0.1","client":"vscode"}""" },
        { typeof(InitializeResult), new InitializeResult("0.1", "0.1.0", ["0.1"]), """{"protocolVersion":"0.1","engineVersion":"0.1.0","formatVersions":["0.1"]}""" },
        { typeof(RenderParams), new RenderParams("file:///a.csd", 3, "class A {}", TextMetrics.Default), $$"""{"uri":"file:///a.csd","documentVersion":3,"text":"class A {}","metrics":{{MetricsJson}}}""" },
        {
            typeof(EditParams),
            new EditParams("file:///a.csd", 3, "class A {}", TextMetrics.Default, new HideEdit("A"), new EditSettings(TypeLevelEdgeForm.Generic, 4, 20, Grid: 10)),
            $$$"""{"uri":"file:///a.csd","documentVersion":3,"text":"class A {}","metrics":{{{MetricsJson}}},"edit":{"kind":"hide","element":"A"},"settings":{"typeLevelEdgeForm":"generic","jogThreshold":4,"minStub":20,"grid":10}}"""
        },
        { typeof(EditSettings), new EditSettings(TypeLevelEdgeForm.String, 4, 20), """{"typeLevelEdgeForm":"string","jogThreshold":4,"minStub":20}""" },
        {
            typeof(EditResult),
            new EditResult(3, [new TextEdit(new Range(new Position(0, 0), new Position(0, 0)), "[Position(1, 2)]\n")]),
            """{"documentVersion":3,"edits":[{"range":{"start":{"line":0,"character":0},"end":{"line":0,"character":0}},"newText":"[Position(1, 2)]\n"}]}"""
        },
        { typeof(ExportParams), new ExportParams("file:///a.csd", "class A {}", TextMetrics.Default, ExportFormat.Svg), $$"""{"uri":"file:///a.csd","text":"class A {}","metrics":{{MetricsJson}},"format":"svg"}""" },
        { typeof(ExportResult), new ExportResult("<svg/>"), """{"content":"<svg/>"}""" },
        { typeof(TextMetrics), TextMetrics.Default, MetricsJson },
    };

    [Theory]
    [MemberData(nameof(RpcCases))]
    public void RequestAndResultTypesMatchTheSpec(Type type, object value, string expected) => AssertRoundTrip(type, value, expected);

    public static TheoryData<HostMessage, string> HostCases() => new()
    {
        { new ModelMessage(2, []), """{"type":"model","documentVersion":2,"diagnostics":[]}""" },
        { new EditRejectedMessage(RejectReason.Stale), """{"type":"editRejected","reason":"stale"}""" },
        { new EditRejectedMessage(RejectReason.Invalid, "Unknown id"), """{"type":"editRejected","reason":"invalid","message":"Unknown id"}""" },
        { new SelectMessage(["A", "A::b"]), """{"type":"select","ids":["A","A::b"]}""" },
        { new ThemeMessage(ThemeKind.HighContrast), """{"type":"theme","kind":"highContrast"}""" },
        { new RenamedMessage([new RenamedId("A::b", "A::c")]), """{"type":"renamed","ids":[{"from":"A::b","to":"A::c"}]}""" },
    };

    [Theory]
    [MemberData(nameof(HostCases))]
    public void HostMessagesMatchTheSpec(HostMessage message, string expected)
    {
        AssertRoundTrip(typeof(HostMessage), message, expected);
        Assert.StartsWith("{\"type\":", JsonSerializer.Serialize(message, ContractJson.Options), StringComparison.Ordinal);
    }

    public static TheoryData<CanvasMessage, string> CanvasCases() => new()
    {
        { new ReadyMessage(TextMetrics.Default), $$"""{"type":"ready","metrics":{{MetricsJson}}}""" },
        { new MetricsChangedMessage(TextMetrics.Default with { CharWidth = 7 }), """{"type":"metricsChanged","metrics":{"fontFamily":"Consolas, 'Cascadia Mono', monospace","fontSize":11,"charWidth":7,"lineHeight":16,"padding":8}}""" },
        { new EditMessage(4, new MoveBoxEdit("A", 1, 2)), """{"type":"edit","documentVersion":4,"edit":{"kind":"moveBox","box":"A","x":1,"y":2}}""" },
        { new OpenAsCodeMessage(), """{"type":"openAsCode"}""" },
        { new OpenAsCodeMessage(new Range(new Position(5, 4), new Position(5, 10))), """{"type":"openAsCode","range":{"start":{"line":5,"character":4},"end":{"line":5,"character":10}}}""" },
        { new ExportMessage(ExportFormat.Svg), """{"type":"export","format":"svg"}""" },
        { new PullInMessage("S.T"), """{"type":"pullIn","box":"S.T"}""" },
    };

    [Theory]
    [MemberData(nameof(CanvasCases))]
    public void CanvasMessagesMatchTheSpec(CanvasMessage message, string expected)
    {
        AssertRoundTrip(typeof(CanvasMessage), message, expected);
        Assert.StartsWith("{\"type\":", JsonSerializer.Serialize(message, ContractJson.Options), StringComparison.Ordinal);
    }

    [Fact]
    public void EveryMessageHasACase()
    {
        static IEnumerable<Type> Cases(Type union) =>
            typeof(HostMessage).Assembly.GetExportedTypes().Where(t => t.BaseType == union).OrderBy(t => t.Name);

        Assert.Equal(Cases(typeof(HostMessage)), HostCases().Select(row => row[0].GetType()).Distinct().OrderBy(t => t.Name));
        Assert.Equal(Cases(typeof(CanvasMessage)), CanvasCases().Select(row => row[0].GetType()).Distinct().OrderBy(t => t.Name));
    }

    [Fact]
    public void MessageTypeMayComeLast()
    {
        var message = JsonSerializer.Deserialize<CanvasMessage>("""{"format":"svg","type":"export"}""", ContractJson.Options);

        Assert.Equal(new ExportMessage(ExportFormat.Svg), message);
    }

    [Theory]
    [InlineData(typeof(HostMessage), """{"type":"explode"}""")]
    [InlineData(typeof(CanvasMessage), """{"type":"explode"}""")]
    [InlineData(typeof(CanvasMessage), """{"type":"export","format":"png"}""")]
    [InlineData(typeof(CanvasMessage), """{"type":"openAsCode","line":3}""")]
    public void InvalidMessagesAreRejected(Type union, string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, union, ContractJson.Options));
    }

    [Theory]
    [InlineData(typeof(HostMessage), """{"ids":["A"]}""")]
    [InlineData(typeof(CanvasMessage), """{"Type":"export","format":"svg"}""")]
    public void MessageWithoutTypeIsRejected(Type union, string json)
    {
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Deserialize(json, union, ContractJson.Options));
    }

    [Fact]
    public void TextMetricsDefaultsAreThoseOfSection8()
    {
        Assert.Equal(new TextMetrics("Consolas, 'Cascadia Mono', monospace", 11, 6.05, 16, 8), TextMetrics.Default);
    }

    [Fact]
    public void ErrorCodesAreThoseOfSection9()
    {
        Assert.Equal(-32010, ErrorCodes.UnsupportedProtocol);
        Assert.Equal(-32011, ErrorCodes.UnreadableText);
        Assert.Equal(-32012, ErrorCodes.InvalidEdit);
        Assert.Equal(-32800, ErrorCodes.RequestCancelled);
    }

    [Fact]
    public void ExportFormatsAreSvgAndMermaid()
    {
        Assert.Equal([ExportFormat.Svg, ExportFormat.Mermaid], Enum.GetValues<ExportFormat>());
        Assert.Equal(ExportFormat.Mermaid, JsonSerializer.Deserialize<ExportFormat>("\"mermaid\"", ContractJson.Options));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ExportFormat>("\"png\"", ContractJson.Options));
    }
}

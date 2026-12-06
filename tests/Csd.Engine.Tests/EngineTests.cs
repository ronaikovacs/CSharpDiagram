using System.Text;
using System.Text.Json;
using Csd.Core.Contracts;
using StreamJsonRpc;

namespace Csd.Engine.Tests;

/// <summary>The engine process end to end over JSON-RPC (diagram-contract 6, 9.2).</summary>
public sealed class EngineTests : IAsyncLifetime
{
    private static readonly string Root = FindRoot();
    private static readonly string Fixture = File.ReadAllText(Path.Combine(Root, "tests", "fixtures", "AbstractFactory.csd"));
    private static readonly EditSettings Settings = new(TypeLevelEdgeForm.Generic, JogThreshold: 4, MinStub: 10);

    private EngineProcess engine = null!;

    public async Task InitializeAsync()
    {
        engine = EngineProcess.Start();
        await engine.Call<InitializeResult>("initialize", new InitializeParams(ProtocolVersion.Current, "test"));
    }

    public async Task DisposeAsync() => await engine.DisposeAsync();

    [Fact]
    public async Task InitializeReportsVersions()
    {
        var result = await engine.Call<InitializeResult>("initialize", new InitializeParams(ProtocolVersion.Current, "test"));

        Assert.Equal(ProtocolVersion.Current, result.ProtocolVersion);
        Assert.Equal(FormatVersion.Supported, result.FormatVersions);
        Assert.False(string.IsNullOrEmpty(result.EngineVersion));
    }

    [Fact]
    public async Task RenderGivesTheGoldenEngineModel()
    {
        var result = await engine.Call<RenderResult>("diagram/render", new RenderParams("file:///AbstractFactory.csd", 5, Fixture, TextMetrics.Default));
        var golden = JsonSerializer.Deserialize<RenderResult>(File.ReadAllText(Path.Combine(Root, "tests", "fixtures", "AbstractFactory.engine.model.json")), ContractJson.Options)!;

        Assert.Equal(5, result.DocumentVersion);
        Assert.Empty(result.Diagnostics);
        Assert.Equal(JsonSerializer.Serialize(golden.Model, ContractJson.Options), JsonSerializer.Serialize(result.Model, ContractJson.Options));
    }

    [Fact]
    public async Task EditGivesTheGoldenText()
    {
        using var goldens = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "tests", "fixtures", "AbstractFactory.edits.json")));
        var moveBox = goldens.RootElement.EnumerateArray().Single(g => g.GetProperty("name").GetString() == "moveBox");
        var edit = moveBox.GetProperty("edit").Deserialize<CanvasEdit>(ContractJson.Options)!;

        var result = await engine.Call<EditResult>("diagram/edit", new EditParams("file:///AbstractFactory.csd", 9, Fixture, TextMetrics.Default, edit, Settings));

        Assert.Equal(9, result.DocumentVersion);
        Assert.Equal(moveBox.GetProperty("expected").GetString(), Apply(Fixture.Replace("\r\n", "\n", StringComparison.Ordinal), result.Edits));
    }

    [Fact]
    public async Task ProtocolMismatchIsUnsupportedProtocol()
    {
        var error = await Assert.ThrowsAsync<RemoteInvocationException>(() => engine.Call<InitializeResult>("initialize", new InitializeParams("9.9", "test")));

        Assert.Equal(ErrorCodes.UnsupportedProtocol, error.ErrorCode);
    }

    [Theory]
    [InlineData("using Csd; namespace S; )))", ErrorCodes.UnreadableText)]
    [InlineData("using Csd;\nnamespace S;\nclass T { }", ErrorCodes.InvalidEdit)]
    public async Task EditErrorsHaveTheirCodes(string text, int code)
    {
        var parameters = new EditParams("file:///a.csd", 1, text, TextMetrics.Default, new MoveBoxEdit("S.Nope", 1, 2), Settings);

        var error = await Assert.ThrowsAnyAsync<RemoteRpcException>(() => engine.Call<EditResult>("diagram/edit", parameters));

        // A StreamJsonRpc client reads -32003 as its own ResponseSerializationFailure (P-02); vscode-jsonrpc keeps the code.
        if (code == ErrorCodes.InvalidEdit)
        {
            Assert.IsType<RemoteSerializationException>(error);
        }
        else
        {
            Assert.Equal(code, Assert.IsType<RemoteInvocationException>(error).ErrorCode);
        }
    }

    [Fact]
    public async Task UnreadableParametersAreInvalidParams()
    {
        object[] calls =
        [
            new { protocolVersion = ProtocolVersion.Current },
            new { protocolVersion = ProtocolVersion.Current, client = "test", extra = 1 },
        ];
        foreach (var parameters in calls)
        {
            // A StreamJsonRpc client reports -32602 as RemoteMethodNotFoundException.
            var error = await Assert.ThrowsAsync<RemoteMethodNotFoundException>(() => engine.Call<object>("initialize", parameters));
            Assert.Equal(-32602, (int)error.ErrorCode);
        }

        var render = await Assert.ThrowsAsync<RemoteMethodNotFoundException>(() => engine.Call<object>("diagram/render", new { uri = "file:///a.csd", documentVersion = "1", text = "", metrics = TextMetrics.Default }));
        Assert.Equal(-32602, (int)render.ErrorCode);
        Assert.Contains("invalid params", engine.Stderr, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{\"kind\":\"nope\",\"box\":\"S.T\",\"x\":1,\"y\":2}")]
    [InlineData("{\"box\":\"S.T\",\"x\":1,\"y\":2}")]
    [InlineData("{\"kind\":\"moveBox\",\"box\":\"S.T\",\"x\":\"1\",\"y\":2}")]
    [InlineData("{\"kind\":\"moveBox\",\"Box\":\"S.T\",\"x\":1,\"y\":2}")]
    public async Task UnreadableEditsAreInvalidEdit(string edit)
    {
        var parameters = new { uri = "file:///a.csd", documentVersion = 1, text = Fixture, metrics = TextMetrics.Default, edit = JsonDocument.Parse(edit).RootElement, settings = Settings };

        // -32003 arrives as RemoteSerializationException in a StreamJsonRpc client (P-02).
        await Assert.ThrowsAsync<RemoteSerializationException>(() => engine.Call<object>("diagram/edit", parameters));
    }

    [Fact]
    public async Task UnreadableTextRendersWithoutAModel()
    {
        var result = await engine.Call<RenderResult>("diagram/render", new RenderParams("file:///a.csd", 1, "using Csd; namespace S; )))", TextMetrics.Default));

        Assert.Null(result.Model);
        Assert.NotEmpty(result.Diagnostics);
    }

    [Fact]
    public async Task CancelledRenderIsCancelledAndTheEngineKeepsWorking()
    {
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(150));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => engine.Call<RenderResult>("diagram/render", new RenderParams("file:///big.csd", 1, BigDiagram(), TextMetrics.Default), cancel.Token));

        var result = await engine.Call<RenderResult>("diagram/render", new RenderParams("file:///AbstractFactory.csd", 2, Fixture, TextMetrics.Default));
        Assert.NotNull(result.Model);
    }

    [Fact]
    public async Task StdoutCarriesOnlyJsonRpcAndLogsGoToStderr()
    {
        // Every response above was parsed from stdout, so stdout is clean; the startup log line is on stderr.
        await engine.Call<RenderResult>("diagram/render", new RenderParams("file:///AbstractFactory.csd", 1, Fixture, TextMetrics.Default));

        Assert.Contains("listening", engine.Stderr, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ShutdownThenExitEndsWithCodeZero()
    {
        await engine.Rpc.InvokeAsync("shutdown");

        var afterShutdown = await Assert.ThrowsAsync<RemoteInvocationException>(() => engine.Call<RenderResult>("diagram/render", new RenderParams("file:///a.csd", 1, Fixture, TextMetrics.Default)));
        Assert.Equal(-32600, afterShutdown.ErrorCode);

        var malformed = await Assert.ThrowsAsync<RemoteInvocationException>(() => engine.Call<object>("diagram/render", new { uri = 1 }));
        Assert.Equal(-32600, malformed.ErrorCode);

        await engine.Rpc.NotifyAsync("exit");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await engine.Process.WaitForExitAsync(timeout.Token);
        Assert.Equal(0, engine.Process.ExitCode);
    }

    [Fact]
    public async Task ExitWithoutShutdownEndsWithCodeOne()
    {
        await engine.Rpc.NotifyAsync("exit");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await engine.Process.WaitForExitAsync(timeout.Token);

        Assert.Equal(1, engine.Process.ExitCode);
    }

    /// <summary>A diagram big enough that rendering takes well over the cancel delay.</summary>
    private static string BigDiagram()
    {
        var text = new StringBuilder("using Csd;\nnamespace Big;\n");
        for (var i = 0; i < 600; i++)
        {
            text.Append("class C").Append(i).Append(" { public C").Append((i + 1) % 600).Append(" Next { get; } public C").Append((i * 7) % 600).Append(" Jump { get; } }\n");
        }

        return text.ToString();
    }

    private static string Apply(string text, IReadOnlyList<TextEdit> edits)
    {
        var offsets = new List<int> { 0 };
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                offsets.Add(i + 1);
            }
        }

        var result = new StringBuilder(text);
        foreach (var edit in edits.Reverse())
        {
            var (start, end) = (offsets[edit.Range.Start.Line] + edit.Range.Start.Character, offsets[edit.Range.End.Line] + edit.Range.End.Character);
            result.Remove(start, end - start).Insert(start, edit.NewText);
        }

        return result.ToString();
    }

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Csd.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Repository root (Csd.slnx) not found.");
    }
}

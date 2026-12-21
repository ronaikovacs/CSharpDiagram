using System.Diagnostics;
using Csd.Core.Contracts;
using Csd.VisualStudio.Engine;
using Csd.VisualStudio.Session;

namespace Csd.VisualStudio.Tests;

/// <summary>The real engine (as packed into the VSIX) driven from .NET Framework (T-0132).</summary>
public sealed class EngineClientTests
{
    private static readonly TextMetrics Metrics = new("Consolas", 11, 6.048, 16, 8);
    private static readonly EditSettings Settings = new(TypeLevelEdgeForm.Generic, 4, 10);

    private static string Root => PackagingTests.RepoRootPath;

    private static string EngineDll
    {
        get
        {
            var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
            return Path.Combine(Root, "src", "Csd.VisualStudio", "obj", configuration, "net48", "engine", "Csd.Engine.dll");
        }
    }

    private static string Fixture => File.ReadAllText(Path.Combine(Root, "examples", "AbstractFactory", "AbstractFactory.csd"));

    [Fact]
    public async Task Renders_and_edits_the_fixture()
    {
        var log = new List<string>();
        using var engine = NewClient(log);
        var render = await engine.RenderAsync(new RenderParams("file:///a.csd", 1, Fixture, Metrics), CancellationToken.None);
        Assert.True(render.GetProperty("model").GetProperty("boxes").GetArrayLength() > 0);
        var box = render.GetProperty("model").GetProperty("boxes")[0].GetProperty("id").GetString()!;

        var edit = await engine.EditAsync(new EditParams("file:///a.csd", 1, Fixture, Metrics, new MoveBoxEdit(box, 400, 300), Settings), CancellationToken.None);

        Assert.NotEmpty(edit.Edits);
        Assert.Contains(log, l => l.StartsWith("engine ", StringComparison.Ordinal) && l.Contains("started"));
    }

    [Fact]
    public async Task Engine_errors_keep_their_code()
    {
        using var engine = NewClient([]);
        var error = await Assert.ThrowsAsync<EngineCallException>(() => engine.EditAsync(new EditParams("file:///a.csd", 1, Fixture, Metrics, new MoveBoxEdit("NoSuchBox", 1, 1), Settings), CancellationToken.None));
        Assert.Equal(ErrorCodes.InvalidEdit, error.Code);
    }

    [Fact]
    public async Task No_runtime_is_reported_as_such()
    {
        using var engine = new EngineClient(() => null, EngineDll, _ => { });
        var error = await Assert.ThrowsAsync<EngineUnavailableException>(() => engine.RenderAsync(new RenderParams("file:///a.csd", 1, "", Metrics), CancellationToken.None));
        Assert.Equal(EngineUnavailableReason.Runtime, error.Reason);
    }

    [Fact]
    public async Task A_dotnet_that_does_not_start_is_reported_as_no_runtime_and_counts_as_an_exit()
    {
        var log = new List<string>();
        using var engine = new EngineClient(() => @"C:\nowhere\dotnet.exe", EngineDll, log.Add);
        for (var i = 0; i <= EngineClient.MaxExits; i++)
        {
            var error = await Assert.ThrowsAsync<EngineUnavailableException>(() => engine.RenderAsync(new RenderParams("file:///a.csd", 1, "", Metrics), CancellationToken.None));
            Assert.Equal(EngineUnavailableReason.Runtime, error.Reason);
        }

        Assert.True(log.Count(l => l.StartsWith("engine failed to start", StringComparison.Ordinal)) == EngineClient.MaxExits + 1, string.Join(" | ", log));
        var limit = await Assert.ThrowsAsync<EngineUnavailableException>(() => engine.RenderAsync(new RenderParams("file:///a.csd", 1, "", Metrics), CancellationToken.None));
        Assert.Equal(EngineUnavailableReason.Restarts, limit.Reason);
        engine.Reset();
        var again = await Assert.ThrowsAsync<EngineUnavailableException>(() => engine.RenderAsync(new RenderParams("file:///a.csd", 1, "", Metrics), CancellationToken.None));
        Assert.Equal(EngineUnavailableReason.Runtime, again.Reason);
        Assert.Contains(log, l => l.StartsWith("engine failed to start", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_engine_that_ends_during_start_is_not_kept_and_the_next_request_tries_again()
    {
        var dotnet = RuntimeLocator.ForMachine(null).Find();
        Assert.True(dotnet is not null, "These tests need an installed .NET 10 runtime.");
        var log = new List<string>();
        using var engine = new EngineClient(() => dotnet, Path.Combine(Path.GetDirectoryName(EngineDll)!, "Missing.dll"), line =>
        {
            lock (log)
            {
                log.Add(line);
            }
        });

        for (var i = 0; i < 2; i++)
        {
            var error = await Assert.ThrowsAsync<EngineCallException>(() => engine.RenderAsync(new RenderParams("file:///a.csd", 1, "", Metrics), CancellationToken.None));
            Assert.StartsWith("The CSD engine", error.Message, StringComparison.Ordinal);
            Assert.Null(engine.ProcessId);
        }

        lock (log)
        {
            Assert.Equal(2, log.Count(l => l.StartsWith("engine start failed", StringComparison.Ordinal)));
        }
    }

    [Fact]
    public async Task A_killed_engine_is_restarted_on_the_next_request()
    {
        using var engine = NewClient([]);
        await engine.RenderAsync(new RenderParams("file:///a.csd", 1, Fixture, Metrics), CancellationToken.None);
        var first = Process.GetProcessById(engine.ProcessId!.Value);
        first.Kill();
        first.WaitForExit();
        await WaitUntilAsync(() => engine.ProcessId is null);

        await engine.RenderAsync(new RenderParams("file:///a.csd", 1, Fixture, Metrics), CancellationToken.None);

        Assert.NotEqual(first.Id, engine.ProcessId);
    }

    [Fact]
    public async Task Dispose_ends_the_engine_and_later_requests_fail()
    {
        var engine = NewClient([]);
        await engine.RenderAsync(new RenderParams("file:///a.csd", 1, Fixture, Metrics), CancellationToken.None);
        var process = Process.GetProcessById(engine.ProcessId!.Value);

        engine.Dispose();

        Assert.True(process.WaitForExit(5000));
        var error = await Assert.ThrowsAsync<EngineUnavailableException>(() => engine.RenderAsync(new RenderParams("file:///a.csd", 1, "", Metrics), CancellationToken.None));
        Assert.Equal(EngineUnavailableReason.Stopped, error.Reason);
    }

    private static EngineClient NewClient(List<string> log)
    {
        var dotnet = RuntimeLocator.ForMachine(null).Find();
        Assert.True(dotnet is not null, "These tests need an installed .NET 10 runtime.");
        return new EngineClient(() => dotnet, EngineDll, line =>
        {
            lock (log)
            {
                log.Add(line);
            }
        });
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
        {
            await Task.Delay(50);
        }

        Assert.True(condition());
    }
}

using System.Diagnostics;
using System.Text.Json;
using Csd.Core.Contracts;
using Csd.VisualStudio.Session;
using StreamJsonRpc;

namespace Csd.VisualStudio.Engine;

/// <summary>Why the engine cannot be used: no runtime, the restart limit (D-55), or the client was disposed.</summary>
public enum EngineUnavailableReason
{
    Runtime,
    Restarts,
    Stopped,
}

public sealed class EngineUnavailableException : Exception
{
    public EngineUnavailableException(string message, EngineUnavailableReason reason)
        : base(message)
    {
        Reason = reason;
    }

    public EngineUnavailableException()
    {
    }

    public EngineUnavailableException(string message)
        : base(message)
    {
    }

    public EngineUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public EngineUnavailableReason Reason { get; }
}

/// <summary>
/// Facade over the engine process (ADR 0011, diagram-contract 6), ported from <c>packages/vscode/src/engineClient.ts</c>:
/// starts on first use with the engine's folder as working directory, <c>initialize</c>, restarts after an exit
/// unless it exited more than <see cref="MaxExits"/> times within a minute (D-55). Dispose closes the pipes, which ends the engine (T-0130).
/// </summary>
public sealed class EngineClient : ISessionEngine, Commands.IConversionEngine, Commands.IDiagramEngine, IDisposable
{
    public const int MaxExits = 3;
    public static readonly TimeSpan ExitWindow = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan ShutdownGrace = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan InitializeTimeout = TimeSpan.FromSeconds(30);

    private readonly Func<string?> dotnet;
    private readonly string engineDll;
    private readonly Action<string> log;
    private readonly Func<DateTime> now;
    private readonly List<DateTime> exits = [];
    private readonly object startLock = new();
    private Running? running;
    private Task<Running>? starting;
    private bool restartRequested;
    private volatile bool disposed;

    /// <param name="dotnet">Finds dotnet.exe; <see langword="null"/>: no runtime (usually <see cref="RuntimeLocator.Find"/>).</param>
    public EngineClient(Func<string?> dotnet, string engineDll, Action<string> log, Func<DateTime>? now = null)
    {
        this.dotnet = dotnet;
        this.engineDll = engineDll;
        this.log = log;
        this.now = now ?? (() => DateTime.UtcNow);
    }

    /// <summary>The running engine's process id, if any.</summary>
    public int? ProcessId => running?.Process.Id;

    public async Task<JsonElement> RenderAsync(RenderParams parameters, CancellationToken cancellationToken) =>
        await RequestAsync<JsonElement>("diagram/render", parameters, cancellationToken);

    public Task<EditResult> EditAsync(EditParams parameters, CancellationToken cancellationToken) =>
        RequestAsync<EditResult>("diagram/edit", parameters, cancellationToken);

    public Task<CreateResult> CreateAsync(CreateParams parameters, CancellationToken cancellationToken) =>
        RequestAsync<CreateResult>("csd/create", parameters, cancellationToken);

    public Task<ConvertResult> AddTypesAsync(ConvertParams parameters, CancellationToken cancellationToken) =>
        RequestAsync<ConvertResult>("csd/addTypes", parameters, cancellationToken);

    public Task<ConvertResult> UpdateAsync(ConvertParams parameters, CancellationToken cancellationToken) =>
        RequestAsync<ConvertResult>("csd/update", parameters, cancellationToken);

    public Task<SkeletonResult> SkeletonAsync(SkeletonParams parameters, CancellationToken cancellationToken) =>
        RequestAsync<SkeletonResult>("csd/skeleton", parameters, cancellationToken);

    public Task<ExportResult> ExportAsync(ExportParams parameters, CancellationToken cancellationToken) =>
        RequestAsync<ExportResult>("diagram/export", parameters, cancellationToken);

    /// <summary>Any engine method of diagram-contract 6.</summary>
    public async Task<T> RequestAsync<T>(string method, object parameters, CancellationToken cancellationToken)
    {
        var engine = await EnsureAsync();
        try
        {
            return await engine.Rpc!.InvokeWithParameterObjectAsync<T>(method, parameters, cancellationToken);
        }
        catch (RemoteInvocationException error)
        {
            throw new EngineCallException(error.ErrorCode, error.Message);
        }
        catch (Exception error) when (error is ConnectionLostException or ObjectDisposedException)
        {
            // The engine ended while the request ran; the next request starts a new one.
            throw new EngineCallException(0, "The CSD engine stopped: " + error.Message);
        }
    }

    /// <summary>Forgets earlier exits, so a user's Restart Engine gets a fresh start (D-55).</summary>
    public void Reset()
    {
        lock (exits)
        {
            exits.Clear();
        }
    }

    /// <summary>Restart Engine: forgets earlier exits and ends the running engine; the next request starts a new one.</summary>
    public void Restart()
    {
        Reset();
        lock (startLock)
        {
            // A start in progress (it may hang until its timeout) is closed as soon as it is done; the next request starts a new one.
            restartRequested = starting is not null;
        }

        var engine = Interlocked.Exchange(ref running, null);
        if (engine is not null)
        {
            // Asked for: not counted as a crash (D-55).
            engine.Stopping = true;
            engine.Close();
        }
    }

    /// <summary>Closes the connection, so the engine ends; kills the process if it has not ended after 2 s.</summary>
    public void Dispose()
    {
        disposed = true;
        var engine = Interlocked.Exchange(ref running, null);
        if (engine is null)
        {
            return;
        }

        engine.Rpc?.Dispose();
        try
        {
            if (!engine.Process.WaitForExit((int)ShutdownGrace.TotalMilliseconds))
            {
                engine.Close();
            }
        }
        catch (InvalidOperationException)
        {
            // Already gone.
        }
    }

    private Task<Running> EnsureAsync()
    {
        if (disposed)
        {
            throw new EngineUnavailableException("The CSD engine has been stopped.", EngineUnavailableReason.Stopped);
        }

        if (running is { } current)
        {
            return Task.FromResult(current);
        }

        lock (startLock)
        {
            if (starting is { } pending)
            {
                return pending;
            }

            // A start that fails at once has already run its finally: never cache it.
            var start = StartAndClearAsync();
            if (!start.IsCompleted)
            {
                starting = start;
            }

            return start;
        }
    }

    private async Task<Running> StartAndClearAsync()
    {
        try
        {
            var engine = await StartAsync();
            lock (startLock)
            {
                // The engine may have ended during initialize, or the client been disposed meanwhile.
                if (restartRequested && !disposed && !engine.HasExited)
                {
                    restartRequested = false;
                    engine.Stopping = true;
                    engine.Close();
                    throw new EngineCallException(0, "The CSD engine was restarted while starting.");
                }

                if (disposed || engine.HasExited)
                {
                    engine.Close();
                    throw disposed
                        ? new EngineUnavailableException("The CSD engine has been stopped.", EngineUnavailableReason.Stopped)
                        : new EngineCallException(0, "The CSD engine stopped while starting.");
                }

                running = engine;
            }

            return engine;
        }
        finally
        {
            lock (startLock)
            {
                starting = null;
            }
        }
    }

    private async Task<Running> StartAsync()
    {
        int recent;
        lock (exits)
        {
            var since = now() - ExitWindow;
            exits.RemoveAll(t => t <= since);
            recent = exits.Count;
        }

        if (recent > MaxExits)
        {
            throw new EngineUnavailableException($"The CSD engine stopped {recent} times within a minute.", EngineUnavailableReason.Restarts);
        }

        var dotnetPath = dotnet() ?? throw new EngineUnavailableException("CSD needs the .NET 10 runtime.", EngineUnavailableReason.Runtime);
        // The engine's own folder as working directory, never the solution (D-84).
        var info = new ProcessStartInfo(dotnetPath, Quote(engineDll))
        {
            WorkingDirectory = Path.GetDirectoryName(engineDll),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        var process = new Process { StartInfo = info, EnableRaisingEvents = true };
        var engine = new Running(process);
        // Subscribed before Start, so an early exit is never missed.
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                log(e.Data);
            }
        };
        process.Exited += (_, _) =>
        {
            engine.HasExited = true;
            log($"engine exited (code {SafeExitCode(process)})");
            if (!engine.Stopping)
            {
                RecordExit();
            }

            Interlocked.CompareExchange(ref running, null, engine);
            engine.Rpc?.Dispose();
        };
        try
        {
            process.Start();
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            // A process that never starts fires no exit; count it, so D-55 applies here too.
            log("engine failed to start: " + error.Message);
            RecordExit();
            process.Dispose();
            throw new EngineUnavailableException("CSD needs the .NET 10 runtime.", EngineUnavailableReason.Runtime);
        }

        try
        {
            process.BeginErrorReadLine();
            var formatter = new SystemTextJsonFormatter { JsonSerializerOptions = new JsonSerializerOptions(ContractJson.Options) };
            engine.Rpc = new JsonRpc(new HeaderDelimitedMessageHandler(process.StandardInput.BaseStream, process.StandardOutput.BaseStream, formatter));
            engine.Rpc.StartListening();
            using var timeout = new CancellationTokenSource(InitializeTimeout);
            var result = await engine.Rpc.InvokeWithParameterObjectAsync<InitializeResult>("initialize", new InitializeParams(ProtocolVersion.Current, "visualstudio"), timeout.Token);
            log($"engine {result.EngineVersion} started (pid {process.Id}, protocol {result.ProtocolVersion})");
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            log("engine start failed: " + error.Message);
            engine.Close();
            throw new EngineCallException(error is RemoteInvocationException remote ? remote.ErrorCode : 0, "The CSD engine did not start: " + error.Message);
        }

        return engine;
    }

    private void RecordExit()
    {
        lock (exits)
        {
            exits.Add(now());
        }
    }

    private static string SafeExitCode(Process process)
    {
        try
        {
            return process.ExitCode.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (InvalidOperationException)
        {
            return "none";
        }
    }

    private static string Quote(string path) => "\"" + path + "\"";

    /// <summary>One engine process and its connection.</summary>
    private sealed class Running
    {
        private volatile bool hasExited;

        public Running(Process process) => Process = process;

        public Process Process { get; }

        public JsonRpc? Rpc { get; set; }

        /// <summary>Set before a Restart Engine ends it, so its exit is not counted.</summary>
        public volatile bool Stopping;

        public bool HasExited
        {
            get => hasExited;
            set => hasExited = value;
        }

        /// <summary>Closes the connection and ends the process; never throws.</summary>
        public void Close()
        {
            Rpc?.Dispose();
            try
            {
                if (!Process.HasExited)
                {
                    Process.Kill();
                }
            }
            catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Already ending.
            }
        }
    }
}

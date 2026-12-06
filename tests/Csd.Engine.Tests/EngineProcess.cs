using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Csd.Core.Contracts;
using StreamJsonRpc;

namespace Csd.Engine.Tests;

/// <summary>Starts <c>dotnet Csd.Engine.dll</c> as the host does (diagram-contract 6.1) and connects a JSON-RPC client to it.</summary>
internal sealed class EngineProcess : IAsyncDisposable
{
    private readonly StringBuilder stderr = new();

    private EngineProcess(Process process, JsonRpc rpc)
    {
        (Process, Rpc) = (process, rpc);
        process.ErrorDataReceived += (_, e) =>
        {
            lock (stderr)
            {
                stderr.AppendLine(e.Data);
            }
        };
        process.BeginErrorReadLine();
    }

    public Process Process { get; }

    public JsonRpc Rpc { get; }

    public string Stderr
    {
        get
        {
            lock (stderr)
            {
                return stderr.ToString();
            }
        }
    }

    public static EngineProcess Start()
    {
        var start = new ProcessStartInfo("dotnet", $"\"{Path.Combine(AppContext.BaseDirectory, "Csd.Engine.dll")}\"")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the engine.");
        var formatter = new SystemTextJsonFormatter { JsonSerializerOptions = new JsonSerializerOptions(ContractJson.Options) };
        var rpc = new JsonRpc(new HeaderDelimitedMessageHandler(process.StandardInput.BaseStream, process.StandardOutput.BaseStream, formatter));
        rpc.StartListening();
        return new EngineProcess(process, rpc);
    }

    public Task<T> Call<T>(string method, object parameters, CancellationToken cancellationToken = default) =>
        Rpc.InvokeWithParameterObjectAsync<T>(method, parameters, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        Rpc.Dispose();
        if (!Process.HasExited)
        {
            Process.Kill(entireProcessTree: true);
            await Process.WaitForExitAsync().ConfigureAwait(false);
        }

        Process.Dispose();
    }
}

using System.Diagnostics;
using System.Text.Json;
using Csd.Core.Contracts;
using StreamJsonRpc;

namespace Csd.VisualStudio;

/// <summary>Spike: the engine process over stdio.</summary>
public sealed class EngineClient : IDisposable
{
    private readonly Process process;
    private readonly JsonRpc rpc;

    private EngineClient(Process process, JsonRpc rpc) => (this.process, this.rpc) = (process, rpc);

    public int ProcessId => process.Id;

    public static async Task<EngineClient> StartAsync(string dotnet, string engineDll, Action<string> log)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo(dotnet, $"\"{engineDll}\"")
            {
                WorkingDirectory = Path.GetDirectoryName(engineDll)!,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            },
        };
        process.ErrorDataReceived += (_, e) => { if (e.Data is { } line) { log(line); } };
        process.Start();
        process.BeginErrorReadLine();
        var formatter = new SystemTextJsonFormatter { JsonSerializerOptions = new JsonSerializerOptions(ContractJson.Options) };
        var rpc = new JsonRpc(new HeaderDelimitedMessageHandler(process.StandardInput.BaseStream, process.StandardOutput.BaseStream, formatter));
        rpc.StartListening();
        var client = new EngineClient(process, rpc);
        await client.CallAsync("initialize", new InitializeParams(ProtocolVersion.Current, "visualstudio"), default);
        return client;
    }

    public Task<JsonElement> CallAsync(string method, object parameters, CancellationToken token)
        => rpc.InvokeWithParameterObjectAsync<JsonElement>(method, parameters, token);

    /// <summary>Closes the pipes without a goodbye, as when Visual Studio crashes; true if the engine then ends by itself.</summary>
    public bool EndsWhenPipesClose(int milliseconds)
    {
        rpc.Dispose();
        process.StandardInput.Close();
        return process.WaitForExit(milliseconds);
    }

    public void Dispose()
    {
        rpc.Dispose();
        try
        {
            if (!process.HasExited && !process.WaitForExit(2000))
            {
                process.Kill();
            }
        }
        catch (InvalidOperationException)
        {
        }

        process.Dispose();
    }
}

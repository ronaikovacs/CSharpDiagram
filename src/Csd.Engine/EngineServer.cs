using Csd.Core.Contracts;
using Csd.Core.Service;
using Microsoft.Extensions.Logging;
using StreamJsonRpc;
using StreamJsonRpc.Protocol;

namespace Csd.Engine;

/// <summary>
/// The JSON-RPC target (diagram-contract 6.2): each method forwards to <see cref="CsdService"/> and turns a
/// <see cref="ServiceException"/> into a JSON-RPC error with its code (9.2). Cancellation gives -32800 (StreamJsonRpc).
/// </summary>
public sealed partial class EngineServer
{
    private readonly ILogger logger;
    private readonly string engineVersion;
    private readonly TaskCompletionSource<int> exited = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile bool shutdown;

    /// <summary>Creates the server.</summary>
    /// <param name="logger">Logs to stderr.</param>
    /// <param name="engineVersion">Reported by <c>initialize</c>.</param>
    public EngineServer(ILogger logger, string engineVersion)
    {
        (this.logger, this.engineVersion) = (logger, engineVersion);
    }

    /// <summary>Completes with the process exit code when <c>exit</c> arrives: 0 after <c>shutdown</c>, else 1 (as in LSP).</summary>
    public Task<int> Exited => exited.Task;

    /// <summary><c>initialize</c>; starts warming Roslyn in the background (D-45).</summary>
    [JsonRpcMethod("initialize", UseSingleObjectParameterDeserialization = true)]
    public InitializeResult Initialize(InitializeParams parameters)
    {
        var result = Serve(() => CsdService.Initialize(parameters, engineVersion));
        LogInitialized(parameters.Client, parameters.ProtocolVersion);
        _ = Task.Run(CsdService.WarmUp);
        return result;
    }

    /// <summary><c>diagram/render</c>.</summary>
    [JsonRpcMethod("diagram/render", UseSingleObjectParameterDeserialization = true)]
    public Task<RenderResult> RenderAsync(RenderParams parameters, CancellationToken cancellationToken) =>
        Task.Run(() => Serve(() => CsdService.Render(parameters, cancellationToken)), cancellationToken);

    /// <summary><c>diagram/edit</c>.</summary>
    [JsonRpcMethod("diagram/edit", UseSingleObjectParameterDeserialization = true)]
    public Task<EditResult> EditAsync(EditParams parameters, CancellationToken cancellationToken) =>
        Task.Run(() => Serve(() => CsdService.Edit(parameters, cancellationToken)), cancellationToken);

    /// <summary><c>shutdown</c>: later requests fail with -32600 (D-43).</summary>
    [JsonRpcMethod("shutdown")]
    public void Shutdown()
    {
        shutdown = true;
        LogShutdown();
    }

    /// <summary><c>exit</c> (notification).</summary>
    [JsonRpcMethod("exit")]
    public void Exit() => exited.TrySetResult(shutdown ? 0 : 1);

    private T Serve<T>(Func<T> request)
    {
        if (shutdown)
        {
            throw new LocalRpcException("The engine is shutting down.") { ErrorCode = (int)JsonRpcErrorCode.InvalidRequest };
        }

        try
        {
            return request();
        }
        catch (ServiceException exception)
        {
            LogRequestFailed(exception.Code, exception.Message);
            throw new LocalRpcException(exception.Message) { ErrorCode = exception.Code };
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Initialized by {Client} (protocol {Protocol}).")]
    private partial void LogInitialized(string client, string protocol);

    [LoggerMessage(Level = LogLevel.Information, Message = "Shutdown requested.")]
    private partial void LogShutdown();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request failed ({Code}): {Message}")]
    private partial void LogRequestFailed(int code, string message);
}

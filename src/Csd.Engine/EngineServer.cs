using System.Text.Json;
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

    /// <summary>True after <c>shutdown</c>.</summary>
    public bool IsShutDown => shutdown;

    /// <summary>Completes with the process exit code when <c>exit</c> arrives: 0 after <c>shutdown</c>, else 1 (as in LSP).</summary>
    public Task<int> Exited => exited.Task;

    /// <summary><c>initialize</c>; starts warming Roslyn in the background (D-45).</summary>
    [JsonRpcMethod("initialize", UseSingleObjectParameterDeserialization = true)]
    public InitializeResult Initialize(JsonElement parameters)
    {
        var (result, client) = Serve(() =>
        {
            var p = Read<InitializeParams>(parameters, "initialize");
            return (CsdService.Initialize(p, engineVersion), p.Client);
        });
        LogInitialized(client, result.ProtocolVersion);
        _ = Task.Run(CsdService.WarmUp);
        return result;
    }

    /// <summary><c>diagram/render</c>.</summary>
    [JsonRpcMethod("diagram/render", UseSingleObjectParameterDeserialization = true)]
    public Task<RenderResult> RenderAsync(JsonElement parameters, CancellationToken cancellationToken) =>
        Task.Run(() => Serve(() => CsdService.Render(Read<RenderParams>(parameters, "diagram/render"), cancellationToken)), cancellationToken);

    /// <summary><c>diagram/edit</c>.</summary>
    [JsonRpcMethod("diagram/edit", UseSingleObjectParameterDeserialization = true)]
    public Task<EditResult> EditAsync(JsonElement parameters, CancellationToken cancellationToken) =>
        Task.Run(() => Serve(() => CsdService.Edit(Read<EditParams>(parameters, "diagram/edit"), cancellationToken)), cancellationToken);

    /// <summary><c>diagram/export</c>.</summary>
    [JsonRpcMethod("diagram/export", UseSingleObjectParameterDeserialization = true)]
    public Task<ExportResult> ExportAsync(JsonElement parameters, CancellationToken cancellationToken) =>
        Task.Run(() => Serve(() => CsdService.Export(Read<ExportParams>(parameters, "diagram/export"), cancellationToken)), cancellationToken);

    /// <summary><c>csd/create</c>.</summary>
    [JsonRpcMethod("csd/create", UseSingleObjectParameterDeserialization = true)]
    public Task<CreateResult> CreateAsync(JsonElement parameters, CancellationToken cancellationToken) =>
        Task.Run(() => Serve(() => CsdService.Create(Read<CreateParams>(parameters, "csd/create"), cancellationToken)), cancellationToken);

    /// <summary><c>csd/addTypes</c>.</summary>
    [JsonRpcMethod("csd/addTypes", UseSingleObjectParameterDeserialization = true)]
    public Task<ConvertResult> AddTypesAsync(JsonElement parameters, CancellationToken cancellationToken) =>
        Task.Run(() => Serve(() => CsdService.AddTypes(Read<ConvertParams>(parameters, "csd/addTypes"), cancellationToken)), cancellationToken);

    /// <summary><c>csd/update</c>.</summary>
    [JsonRpcMethod("csd/update", UseSingleObjectParameterDeserialization = true)]
    public Task<ConvertResult> UpdateAsync(JsonElement parameters, CancellationToken cancellationToken) =>
        Task.Run(() => Serve(() => CsdService.Update(Read<ConvertParams>(parameters, "csd/update"), cancellationToken)), cancellationToken);

    /// <summary><c>csd/skeleton</c>.</summary>
    [JsonRpcMethod("csd/skeleton", UseSingleObjectParameterDeserialization = true)]
    public Task<SkeletonResult> SkeletonAsync(JsonElement parameters, CancellationToken cancellationToken) =>
        Task.Run(() => Serve(() => CsdService.Skeleton(Read<SkeletonParams>(parameters, "csd/skeleton"), cancellationToken)), cancellationToken);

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

    /// <summary>
    /// Reads the params with the contract options. Unreadable params are -32602; for <c>diagram/edit</c> a bad <c>edit</c>
    /// (unknown kind, wrong or unknown property) is invalidEdit (diagram-contract 9.2).
    /// </summary>
    private T Read<T>(JsonElement parameters, string method)
        where T : class
    {
        try
        {
            return parameters.Deserialize<T>(ContractJson.Options) ?? throw new JsonException("The params are null.");
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            var path = (e as JsonException)?.Path ?? "$";
            var inEdit = method == "diagram/edit" && (path.StartsWith("$.edit", StringComparison.Ordinal) || e is NotSupportedException);
            var code = inEdit ? ErrorCodes.InvalidEdit : (int)JsonRpcErrorCode.InvalidParams;
            LogRequestFailed(code, $"{method}: invalid params at {path}: {e.Message}");
            throw new LocalRpcException($"Invalid params at {path}: {e.Message}") { ErrorCode = code };
        }
    }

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

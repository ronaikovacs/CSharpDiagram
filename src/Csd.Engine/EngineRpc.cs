using System.Text.Json;
using Microsoft.Extensions.Logging;
using StreamJsonRpc;
using StreamJsonRpc.Protocol;

namespace Csd.Engine;

/// <summary>
/// JSON-RPC connection with the engine's error mapping: errors raised on purpose (<see cref="LocalRpcException"/>) keep
/// their code; anything failing after <c>shutdown</c> is -32600; any other exception is logged and sent as -32603 without
/// internals. Params are read by <see cref="EngineServer"/> itself, so unreadable params get -32602 / invalidEdit there.
/// </summary>
public sealed partial class EngineRpc : JsonRpc
{
    private readonly EngineServer server;
    private readonly ILogger logger;

    /// <summary>Creates the connection.</summary>
    public EngineRpc(IJsonRpcMessageHandler handler, EngineServer server, ILogger logger)
        : base(handler)
    {
        (this.server, this.logger) = (server, logger);
    }

    /// <inheritdoc/>
    protected override JsonRpcError.ErrorDetail CreateErrorDetails(JsonRpcRequest request, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (server.IsShutDown)
        {
            return new JsonRpcError.ErrorDetail { Code = JsonRpcErrorCode.InvalidRequest, Message = "The engine is shutting down." };
        }

        if (Find<LocalRpcException>(exception) is { } local)
        {
            return new JsonRpcError.ErrorDetail { Code = (JsonRpcErrorCode)local.ErrorCode, Message = local.Message };
        }

        var method = request.Method ?? "";
        if (Find<JsonException>(exception) is { } json)
        {
            return Rejected(method, (int)JsonRpcErrorCode.InvalidParams, $"Invalid parameters at {json.Path ?? "$"}: {json.Message}");
        }

        LogUnexpected(exception, method);
        return new JsonRpcError.ErrorDetail { Code = JsonRpcErrorCode.InternalError, Message = "Internal engine error; see the engine log." };
    }

    private JsonRpcError.ErrorDetail Rejected(string method, int code, string message)
    {
        LogRejected(method, code, message);
        return new JsonRpcError.ErrorDetail { Code = (JsonRpcErrorCode)code, Message = message };
    }

    private static T? Find<T>(Exception? exception)
        where T : Exception
    {
        for (var e = exception; e is not null; e = e.InnerException)
        {
            if (e is T match)
            {
                return match;
            }
        }

        return null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rejected {Method} ({Code}): {Message}")]
    private partial void LogRejected(string method, int code, string message);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unexpected failure in {Method}.")]
    private partial void LogUnexpected(Exception exception, string method);
}

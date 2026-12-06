using System.Reflection;
using System.Text.Json;
using Csd.Core.Contracts;
using Csd.Engine;
using Microsoft.Extensions.Logging;
using StreamJsonRpc;

// The engine process (diagram-contract 6.1): JSON-RPC over stdin/stdout with Content-Length framing; logs on stderr only.
// The host reads stderr as UTF-8, also on Windows.
Console.OutputEncoding = System.Text.Encoding.UTF8;
using var loggerFactory = LoggerFactory.Create(builder => builder
    .SetMinimumLevel(LogLevel.Information)
    .AddSimpleConsole(options => options.SingleLine = true)
    .AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace));
var logger = loggerFactory.CreateLogger("Csd.Engine");

var version = typeof(EngineServer).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
var formatter = new SystemTextJsonFormatter { JsonSerializerOptions = new JsonSerializerOptions(ContractJson.Options) };
var handler = new HeaderDelimitedMessageHandler(Console.OpenStandardOutput(), Console.OpenStandardInput(), formatter);
var server = new EngineServer(logger, version);

using var rpc = new EngineRpc(handler, server, logger);
rpc.AddLocalRpcTarget(server, new JsonRpcTargetOptions { AllowNonPublicInvocation = false });
rpc.StartListening();
logger.LogInformation("Csd.Engine {Version} listening (protocol {Protocol}).", version, ProtocolVersion.Current);

// Exit code 1 when the stream ends without `exit` (the host went away), as in LSP.
var finished = await Task.WhenAny(server.Exited, rpc.Completion).ConfigureAwait(false);
return finished == server.Exited ? await server.Exited.ConfigureAwait(false) : 1;

using System.Diagnostics;
using Microsoft.CodeAnalysis.CSharp;
using StreamJsonRpc;

// T-0006 engine stub: JSON-RPC 2.0 over stdin/stdout with LSP framing (Content-Length headers). Logs go to stderr.
var started = Stopwatch.StartNew();
var formatter = new SystemTextJsonFormatter();
formatter.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
var handler = new HeaderDelimitedMessageHandler(Console.OpenStandardOutput(), Console.OpenStandardInput(), formatter);
var server = new EngineStub(started);
using var rpc = new JsonRpc(handler);
rpc.AddLocalRpcTarget(server, new JsonRpcTargetOptions { MethodNameTransform = CommonMethodNameTransforms.CamelCase, UseSingleObjectParameterDeserialization = true });
rpc.StartListening();
Console.Error.WriteLine($"[engine] listening after {started.ElapsedMilliseconds} ms, pid {Environment.ProcessId}");
await Task.WhenAny(rpc.Completion, server.Exit.Task).ConfigureAwait(false);
Console.Error.WriteLine("[engine] exiting");
return 0;

public sealed record InitializeParams(string ProtocolVersion, string Client);
public sealed record InitializeResult(string ProtocolVersion, string EngineVersion, string[] FormatVersions, long ProcessUptimeMs, string Runtime);
public sealed record ParseParams(string Text);
public sealed record ParseResult(int Types, long Ms);

public sealed class EngineStub(Stopwatch started)
{
    public TaskCompletionSource Exit { get; } = new();

    public InitializeResult Initialize(InitializeParams p) =>
        new(p.ProtocolVersion, "0.0.0-spike", ["0.1"], started.ElapsedMilliseconds, System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription);

    public void Shutdown() { }

    [JsonRpcMethod("exit")]
    public void ExitNotification() => Exit.TrySetResult();

    // First call measures Roslyn load + JIT; later calls are warm.
    [JsonRpcMethod("diagram/parse", UseSingleObjectParameterDeserialization = true)]
    public Task<ParseResult> ParseAsync(ParseParams p) => Task.Run(() =>
    {
        var sw = Stopwatch.StartNew();
        var root = CSharpSyntaxTree.ParseText(p.Text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();
        var n = root.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.BaseTypeDeclarationSyntax>().Count();
        return new ParseResult(n, sw.ElapsedMilliseconds);
    });

    [JsonRpcMethod("debug/slow")]
    public async Task<string> SlowAsync(CancellationToken ct)
    {
        await Task.Delay(10_000, ct).ConfigureAwait(false);
        return "finished";
    }

    [JsonRpcMethod("debug/crash")]
    public void Crash() => Environment.Exit(3);
}

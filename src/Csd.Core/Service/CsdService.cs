using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Editing;
using Csd.Core.Model;

namespace Csd.Core.Service;

/// <summary>
/// The engine's one entry point (Facade, ADR 0009): one method per engine request of diagram-contract 6.2. Stateless: every
/// call carries the full text.
/// </summary>
public static class CsdService
{
    private const string WarmUpText = "using Csd;\nnamespace W;\n[Position(0, 0)] class A { public B B { get; } }\nclass B { }\n";

    /// <summary><c>initialize</c>: checks the protocol version (D-44) and reports what this engine supports.</summary>
    /// <param name="parameters">The client's protocol version and name.</param>
    /// <param name="engineVersion">The engine's version, reported back.</param>
    /// <exception cref="ServiceException"><see cref="ErrorCodes.UnsupportedProtocol"/> for any other protocol version.</exception>
    public static InitializeResult Initialize(InitializeParams parameters, string engineVersion)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters.ProtocolVersion != ProtocolVersion.Current)
        {
            throw new ServiceException(ErrorCodes.UnsupportedProtocol, $"Protocol version '{parameters.ProtocolVersion}' is not supported; this engine speaks '{ProtocolVersion.Current}'.");
        }

        return new InitializeResult(ProtocolVersion.Current, engineVersion, FormatVersion.Supported);
    }

    /// <summary><c>diagram/render</c>: parses and renders the text.</summary>
    /// <remarks>The model is absent when the text has no types and has syntax errors (nothing can be drawn).</remarks>
    /// <exception cref="OperationCanceledException">The request was cancelled.</exception>
    public static RenderResult Render(RenderParams parameters, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var model = CsdParser.Parse(parameters.Text, cancellationToken);
        if (model.Types.Count == 0 && model.Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error))
        {
            return new RenderResult(parameters.DocumentVersion, model.Diagnostics);
        }

        var diagram = DiagramBuilder.Build(model, parameters.Metrics, cancellationToken);
        return new RenderResult(parameters.DocumentVersion, [.. model.Diagnostics, .. diagram.Diagnostics], diagram.Model);
    }

    /// <summary><c>diagram/edit</c>: the text edits for a canvas edit.</summary>
    /// <exception cref="ServiceException"><see cref="ErrorCodes.InvalidEdit"/> or <see cref="ErrorCodes.UnreadableText"/>.</exception>
    /// <exception cref="OperationCanceledException">The request was cancelled.</exception>
    public static EditResult Edit(EditParams parameters, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var outcome = EditApplier.Apply(parameters.Text, parameters.Edit, parameters.Settings, parameters.Metrics, cancellationToken);
        return outcome.Error is { } error
            ? throw new ServiceException(error.Code, error.Message)
            : new EditResult(parameters.DocumentVersion, outcome.Edits);
    }

    /// <summary>Parses and renders a small text once, so Roslyn is loaded and compiled before the first real request (D-45).</summary>
    public static void WarmUp() => Render(new RenderParams("warmup:", 0, WarmUpText, TextMetrics.Default));
}

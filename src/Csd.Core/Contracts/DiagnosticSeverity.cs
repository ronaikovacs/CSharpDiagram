namespace Csd.Core.Contracts;

/// <summary>Severity of a diagnostic (diagram-contract 6.3).</summary>
public enum DiagnosticSeverity
{
    /// <summary>An error.</summary>
    Error,

    /// <summary>A warning.</summary>
    Warning,

    /// <summary>An informational message.</summary>
    Info,
}

namespace Csd.Core.Contracts;

/// <summary>A problem in the document text (diagram-contract 6.3).</summary>
/// <param name="Range">Where the problem is.</param>
/// <param name="Severity">How severe it is.</param>
/// <param name="Code">"CSD0001", …; Roslyn syntax errors keep their own code, e.g. "CS1002".</param>
/// <param name="Message">The message shown to the user.</param>
public sealed record Diagnostic(Range Range, DiagnosticSeverity Severity, string Code, string Message);

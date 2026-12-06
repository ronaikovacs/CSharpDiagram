namespace Csd.Core.Editing;

/// <summary>Why an edit failed (diagram-contract 9.2).</summary>
/// <param name="Code"><see cref="Contracts.ErrorCodes.InvalidEdit"/> or <see cref="Contracts.ErrorCodes.UnreadableText"/>.</param>
/// <param name="Message">A message for logs.</param>
public sealed record EditError(int Code, string Message);

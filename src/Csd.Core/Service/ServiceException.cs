using System.Diagnostics.CodeAnalysis;

namespace Csd.Core.Service;

/// <summary>A request the engine cannot serve; the engine sends <see cref="Code"/> as the JSON-RPC error code (diagram-contract 9.2).</summary>
[SuppressMessage("Design", "CA1032:Implement standard exception constructors", Justification = "Every ServiceException needs an error code; constructors without one would invite a wrong default.")]
public sealed class ServiceException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="code">One of <see cref="Contracts.ErrorCodes"/>.</param>
    /// <param name="message">A message for logs.</param>
    public ServiceException(int code, string message)
        : base(message)
    {
        Code = code;
    }

    /// <summary>The JSON-RPC error code.</summary>
    public int Code { get; }
}

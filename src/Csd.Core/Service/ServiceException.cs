namespace Csd.Core.Service;

/// <summary>A request the engine cannot serve; the engine sends <see cref="Code"/> as the JSON-RPC error code (diagram-contract 9.2).</summary>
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

    /// <summary>Creates the exception with <see cref="Contracts.ErrorCodes.InvalidEdit"/>.</summary>
    public ServiceException()
        : this(Contracts.ErrorCodes.InvalidEdit, "Invalid request.")
    {
    }

    /// <summary>Creates the exception with <see cref="Contracts.ErrorCodes.InvalidEdit"/>.</summary>
    /// <param name="message">A message for logs.</param>
    public ServiceException(string message)
        : this(Contracts.ErrorCodes.InvalidEdit, message)
    {
    }

    /// <summary>Creates the exception with <see cref="Contracts.ErrorCodes.InvalidEdit"/>.</summary>
    /// <param name="message">A message for logs.</param>
    /// <param name="innerException">The cause.</param>
    public ServiceException(string message, Exception innerException)
        : base(message, innerException)
    {
        Code = Contracts.ErrorCodes.InvalidEdit;
    }

    /// <summary>The JSON-RPC error code.</summary>
    public int Code { get; }
}

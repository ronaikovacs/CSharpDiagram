using Csd.Core.Contracts;

namespace Csd.Core.Editing.Internal;

/// <summary>Raised inside Editing when an edit cannot be applied; <see cref="EditApplier"/> turns it into an <see cref="EditError"/> (D-37).</summary>
internal sealed class EditFailure(int code, string message) : Exception(message)
{
    public int Code { get; } = code;

    public static EditFailure Invalid(string message) => new(ErrorCodes.InvalidEdit, message);
}

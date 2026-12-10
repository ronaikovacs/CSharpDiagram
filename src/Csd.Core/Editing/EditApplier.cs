using Csd.Core.Contracts;
using Csd.Core.Editing.Internal;

namespace Csd.Core.Editing;

/// <summary>Turns a canvas edit into minimal text edits on the <c>.csd</c> text (diagram-contract 5; Facade over the handlers).</summary>
public static class EditApplier
{
    /// <summary>Applies <paramref name="edit"/> to <paramref name="text"/>. Stateless: the text is parsed and rendered here.</summary>
    /// <param name="text">The current document text.</param>
    /// <param name="edit">What the user did on the canvas.</param>
    /// <param name="settings">Edit settings from the host (diagram-contract 6.2).</param>
    /// <param name="metrics">Text metrics, so the geometry matches what the canvas showed.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Non-overlapping text edits sorted by position, or an error and no edits.</returns>
    public static EditOutcome Apply(string text, CanvasEdit edit, EditSettings settings, TextMetrics metrics, CancellationToken cancellationToken = default)
    {
        try
        {
            var final = Handlers.Apply(text, edit, settings, metrics, cancellationToken);
            var edits = TextDiff.Edits(text, final);
            if (edits.Count == 0)
            {
                return new EditOutcome(edits);
            }

            var renamed = Renames.Of(text, final, edit, metrics, cancellationToken);
            return new EditOutcome(edits, Renamed: renamed, Added: Additions.Of(text, final, edit, renamed, metrics, cancellationToken));
        }
        catch (EditFailure failure)
        {
            return new EditOutcome([], new EditError(failure.Code, failure.Message));
        }
    }
}

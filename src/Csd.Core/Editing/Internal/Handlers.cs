using Csd.Core.Contracts;

namespace Csd.Core.Editing.Internal;

/// <summary>One handler per edit kind (Command, ADR 0009); <see cref="Apply"/> picks the handler for an edit.</summary>
internal static class Handlers
{
    private static readonly Dictionary<Type, Func<CanvasEdit, EditContext, string>> ByKind = new()
    {
        [typeof(MoveBoxEdit)] = (e, c) => BoxHandlers.Move((MoveBoxEdit)e, c),
        [typeof(ResizeBoxEdit)] = (e, c) => BoxHandlers.Resize((ResizeBoxEdit)e, c),
        [typeof(ResetSizeEdit)] = (e, c) => BoxHandlers.ResetSize((ResetSizeEdit)e, c),
        [typeof(SetCollapsedEdit)] = (e, c) => BoxHandlers.SetCollapsed((SetCollapsedEdit)e, c),
        [typeof(SetColorEdit)] = (e, c) => BoxHandlers.SetColor((SetColorEdit)e, c),
        [typeof(AddNoteEdit)] = (e, c) => NoteHandlers.Add((AddNoteEdit)e, c),
        [typeof(MoveNoteEdit)] = (e, c) => NoteHandlers.Move((MoveNoteEdit)e, c),
        [typeof(SetNoteTextEdit)] = (e, c) => NoteHandlers.SetText((SetNoteTextEdit)e, c),
        [typeof(DeleteNoteEdit)] = (e, c) => NoteHandlers.Delete((DeleteNoteEdit)e, c),
        [typeof(SetAnchorEdit)] = (e, c) => EdgeHandlers.SetAnchor((SetAnchorEdit)e, c),
        [typeof(ResetAnchorEdit)] = (e, c) => EdgeHandlers.ResetAnchor((ResetAnchorEdit)e, c),
        [typeof(ResetRouteEdit)] = (e, c) => EdgeHandlers.ResetRoute((ResetRouteEdit)e, c),
        [typeof(MoveLabelEdit)] = (e, c) => EdgeHandlers.MoveLabel((MoveLabelEdit)e, c),
        [typeof(SetEdgeKindEdit)] = (e, c) => EdgeHandlers.SetEdgeKind((SetEdgeKindEdit)e, c),
        [typeof(RerouteEdgeEdit)] = (e, c) => RerouteHandler.Reroute((RerouteEdgeEdit)e, c),
        [typeof(HideEdit)] = (e, c) => VisibilityHandlers.Hide((HideEdit)e, c),
        [typeof(ShowEdit)] = (e, c) => VisibilityHandlers.Show((ShowEdit)e, c),
    };

    /// <summary>The text after <paramref name="edit"/>.</summary>
    public static string Apply(string text, CanvasEdit edit, EditSettings settings, TextMetrics metrics, CancellationToken cancellationToken)
    {
        var handler = ByKind.GetValueOrDefault(edit.GetType()) ?? throw EditFailure.Invalid($"Edit kind '{edit.GetType().Name}' is not supported yet.");
        return handler(edit, EditContext.Create(text, settings, metrics, cancellationToken));
    }
}

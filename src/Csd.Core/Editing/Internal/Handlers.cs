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
        [typeof(SetTitleEdit)] = (e, c) => SettingsHandlers.SetTitle((SetTitleEdit)e, c),
        [typeof(SetMemberStyleEdit)] = (e, c) => SettingsHandlers.SetMemberStyle((SetMemberStyleEdit)e, c),
        [typeof(SetTemplateBoxesEdit)] = (e, c) => SettingsHandlers.SetTemplateBoxes((SetTemplateBoxesEdit)e, c),
        [typeof(SetDependenciesEdit)] = (e, c) => SettingsHandlers.SetDependencies((SetDependenciesEdit)e, c),
        [typeof(SetScopeEdit)] = (e, c) => SettingsHandlers.SetScope((SetScopeEdit)e, c),
        [typeof(RenameMemberEdit)] = (e, c) => MemberHandlers.Rename((RenameMemberEdit)e, c),
        [typeof(SetQualifierEdit)] = (e, c) => QualifierHandlers.Set((SetQualifierEdit)e, c),
        [typeof(SetMultiplicityEdit)] = (e, c) => MemberHandlers.SetMultiplicity((SetMultiplicityEdit)e, c),
        [typeof(SetAccessEdit)] = (e, c) => AccessHandlers.SetAccess((SetAccessEdit)e, c),
        [typeof(SetTypeKindEdit)] = (e, c) => KindHandlers.SetTypeKind((SetTypeKindEdit)e, c),
        [typeof(AddMemberEdit)] = (e, c) => AddMemberHandler.Add((AddMemberEdit)e, c),
        [typeof(EditMemberEdit)] = (e, c) => EditMemberHandler.Edit((EditMemberEdit)e, c),
        [typeof(AddBaseTypeEdit)] = (e, c) => AddBaseTypeHandler.Add((AddBaseTypeEdit)e, c),
        [typeof(DeleteMemberEdit)] = (e, c) => EditMemberHandler.Delete((DeleteMemberEdit)e, c),
        [typeof(AddTypeEdit)] = (e, c) => TypeHandlers.Add((AddTypeEdit)e, c),
        [typeof(DeleteTypeEdit)] = (e, c) => TypeHandlers.Delete((DeleteTypeEdit)e, c),
        [typeof(RemoveBaseTypeEdit)] = (e, c) => TypeHandlers.RemoveBase((RemoveBaseTypeEdit)e, c),
        [typeof(SetTypeParametersEdit)] = (e, c) => TypeParameterEditor.Apply((SetTypeParametersEdit)e, c),
        [typeof(RenameTypeEdit)] = (e, c) => TypeHandlers.Rename((RenameTypeEdit)e, c),
        [typeof(ArrangeEdit)] = (e, c) => ArrangeHandler.Apply((ArrangeEdit)e, c),
    };

    /// <summary>The text after <paramref name="edit"/>.</summary>
    public static string Apply(string text, CanvasEdit edit, EditSettings settings, TextMetrics metrics, CancellationToken cancellationToken)
    {
        // D-36: each edit applies to the text left by the previous one; ids are resolved again each time. A failure fails all.
        if (edit is BatchEdit batch)
        {
            return batch.Edits.Aggregate(text, (current, next) => Apply(current, next, settings, metrics, cancellationToken));
        }

        var handler = ByKind.GetValueOrDefault(edit.GetType()) ?? throw EditFailure.Invalid($"Edit kind '{edit.GetType().Name}' is not supported yet.");
        var context = EditContext.Create(text, settings, metrics, cancellationToken);
        if (FieldSplitter.Split(edit, context) is { } split)
        {
            // D-173: the edit applies to the member's own declaration.
            context = EditContext.Create(split, settings, metrics, cancellationToken);
        }

        return handler(edit, context);
    }
}

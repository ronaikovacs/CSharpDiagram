namespace Csd.VisualStudio.Session;

/// <summary>The document's undo history as the diagram needs it (adapter over the text buffer's history).</summary>
public interface IUndoTarget
{
    bool CanUndo { get; }

    bool CanRedo { get; }

    void Undo();

    void Redo();
}

/// <summary>
/// Visual Studio's Edit.Undo and Edit.Redo (Ctrl+Z / Ctrl+Y) on the diagram view go to the text's own history, as in VS Code (T-0135).
/// Save needs nothing here: the document is the text buffer, which Visual Studio saves.
/// </summary>
public static class UndoCommands
{
    /// <summary>VSConstants.VSStd97CmdID.Undo and .Redo in the standard command set.</summary>
    public const uint UndoId = 43;
    public const uint RedoId = 29;

    /// <summary>Whether the command is ours and enabled; <c>null</c> when it is not ours.</summary>
    public static bool? Query(uint id, IUndoTarget target) => id switch
    {
        UndoId => target.CanUndo,
        RedoId => target.CanRedo,
        _ => null,
    };

    /// <summary>Runs the command; <c>false</c> when it is not ours or there is nothing to undo or redo.</summary>
    public static bool Execute(uint id, IUndoTarget target)
    {
        if (Query(id, target) != true)
        {
            return false;
        }

        if (id == UndoId)
        {
            target.Undo();
        }
        else
        {
            target.Redo();
        }

        return true;
    }
}

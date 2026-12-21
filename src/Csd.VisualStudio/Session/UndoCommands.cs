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

    /// <summary>VSConstants.VSStd97CmdID.SaveProjectItem: File.Save of the active document.</summary>
    public const uint SaveId = 331;

    /// <summary>
    /// The key message of the Visual Studio host page (<c>{"type":"csd.vs.key","key":"undo"|"redo"|"save"}</c>, not part of the canvas contract)
    /// as a standard command id; <c>null</c> for any other message.
    /// </summary>
    public static uint? KeyCommand(string json)
    {
        if (!json.StartsWith("{\"type\":\"csd.vs.key\"", StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("key", out var key) ? key.GetString() switch
            {
                "undo" => UndoId,
                "redo" => RedoId,
                "save" => SaveId,
                _ => null,
            } : null;
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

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

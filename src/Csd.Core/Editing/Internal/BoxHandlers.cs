using Csd.Core.Contracts;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary>Box edits (diagram-contract 5.1): <c>Position</c>, <c>Size</c>, <c>Collapsed</c>, <c>Color</c> on the type.</summary>
internal static class BoxHandlers
{
    public static string Move(MoveBoxEdit edit, EditContext c)
    {
        var owner = TypeOwner(edit.Box, c);
        var (x, y) = (Coordinates.Whole(edit.X, c.Settings.Grid), Coordinates.Whole(edit.Y, c.Settings.Grid));
        return AttributeWriter.Set(c.Text, owner, "Position", $"{Coordinates.Int(x)}, {Coordinates.Int(y)}", a => a is A.Position);
    }

    public static string Resize(ResizeBoxEdit edit, EditContext c)
    {
        var owner = TypeOwner(edit.Box, c);
        var (w, h) = (Math.Max(1, Coordinates.Whole(edit.Width, c.Settings.Grid)), Math.Max(1, Coordinates.Whole(edit.Height, c.Settings.Grid)));
        return AttributeWriter.Set(c.Text, owner, "Size", $"{Coordinates.Int(w)}, {Coordinates.Int(h)}", a => a is A.Size);
    }

    public static string ResetSize(ResetSizeEdit edit, EditContext c) =>
        AttributeWriter.RemoveAll(c.Text, TypeOwner(edit.Box, c), a => a is A.Size);

    public static string SetCollapsed(SetCollapsedEdit edit, EditContext c)
    {
        var owner = TypeOwner(edit.Box, c);
        if (!edit.Collapsed)
        {
            return AttributeWriter.RemoveAll(c.Text, owner, a => a is A.Collapsed);
        }

        return c.Box(edit.Box).Type.Attributes.Any(a => a is A.Collapsed) ? c.Text : AttributeWriter.Add(c.Text, owner, "Collapsed", null);
    }

    public static string SetColor(SetColorEdit edit, EditContext c)
    {
        var owner = TypeOwner(edit.Box, c);
        return edit.Color is null
            ? AttributeWriter.RemoveAll(c.Text, owner, a => a is A.Color)
            : AttributeWriter.Set(c.Text, owner, "Color", AttributeWriter.Literal(edit.Color), a => a is A.Color);
    }

    private static Owner TypeOwner(string boxId, EditContext c) => new Owner.Type(c.Box(boxId).Type.Id);
}

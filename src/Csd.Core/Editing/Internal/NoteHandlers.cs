using Csd.Core.Contracts;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary>
/// Note edits (diagram-contract 5.1): file notes store absolute coordinates, type and member notes coordinates relative
/// to the type's box (csd-syntax 4.1).
/// </summary>
internal static class NoteHandlers
{
    public static string Add(AddNoteEdit edit, EditContext c)
    {
        var (owner, origin) = OwnerAndOrigin(c, edit.Owner);
        return AttributeWriter.Add(c.Text, owner, "Note", Arguments(edit.Text, edit.X - origin.X, edit.Y - origin.Y, c));
    }

    public static string Move(MoveNoteEdit edit, EditContext c)
    {
        var (owner, ownerId, index) = Elements.Note(c, edit.Note);
        var origin = OwnerAndOrigin(c, ownerId).Origin;
        var (x, y) = (Coordinates.Whole(edit.X - origin.X, c.Settings.Grid), Coordinates.Whole(edit.Y - origin.Y, c.Settings.Grid));

        // Only x and y change; the text argument stays as written (verbatim strings, constants).
        return AttributeWriter.ReplaceAt(c.Text, owner, a => a is A.Note, index, "Note", current => $"{current[0]}, {Coordinates.Int(x)}, {Coordinates.Int(y)}");
    }

    public static string SetText(SetNoteTextEdit edit, EditContext c)
    {
        var (owner, ownerId, index) = Elements.Note(c, edit.Note);
        var note = NotesOf(c, ownerId).ElementAt(index);
        return AttributeWriter.ReplaceAt(c.Text, owner, a => a is A.Note, index, "Note", $"{AttributeWriter.Literal(edit.Text)}, {Coordinates.Int(note.X)}, {Coordinates.Int(note.Y)}");
    }

    public static string Delete(DeleteNoteEdit edit, EditContext c)
    {
        var (owner, _, index) = Elements.Note(c, edit.Note);
        return AttributeWriter.RemoveAt(c.Text, owner, a => a is A.Note, index);
    }

    private static string Arguments(string text, double x, double y, EditContext c) =>
        $"{AttributeWriter.Literal(text)}, {Coordinates.Int(Coordinates.Whole(x, c.Settings.Grid))}, {Coordinates.Int(Coordinates.Whole(y, c.Settings.Grid))}";

    /// <summary>Where the note is written and the point its coordinates are relative to.</summary>
    private static (Owner Owner, Point Origin) OwnerAndOrigin(EditContext c, string ownerId)
    {
        if (ownerId == "file")
        {
            return (Owner.FileLevel, new Point(0, 0));
        }

        var (owner, type, member) = Elements.Find(c, ownerId);
        if (!Elements.IsVisible(c, type, member))
        {
            throw EditFailure.Invalid($"'{ownerId}' is hidden.");
        }

        var box = c.Diagram.Model.Boxes.Single(b => b.Id == type.Id).Bounds;
        return (owner, new Point(box.X, box.Y));
    }

    private static IEnumerable<A.Note> NotesOf(EditContext c, string ownerId)
    {
        if (ownerId == "file")
        {
            return c.Model.File.Attributes.OfType<A.Note>();
        }

        var (_, type, member) = Elements.Find(c, ownerId);
        return (member?.Attributes ?? type.Attributes).OfType<A.Note>();
    }
}

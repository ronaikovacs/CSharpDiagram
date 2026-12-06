using Csd.Core.Contracts;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary><c>hide</c> and <c>show</c> (diagram-contract 5.1, csd-syntax 4.5; D-38).</summary>
internal static class VisibilityHandlers
{
    public static string Hide(HideEdit edit, EditContext c)
    {
        var (owner, type, member) = Elements.Find(c, edit.Element);
        if (!Elements.IsVisible(c, type, member))
        {
            return c.Text;
        }

        var text = AttributeWriter.RemoveAll(c.Text, owner, a => a is A.Show);
        var after = EditContext.Create(text, c.Settings, c.Metrics, CancellationToken.None);
        var (_, t2, m2) = Elements.Find(after, edit.Element);
        return Elements.IsVisible(after, t2, m2) ? AttributeWriter.Add(text, owner, "Hide", null) : text;
    }

    public static string Show(ShowEdit edit, EditContext c)
    {
        var (owner, type, member) = Elements.Find(c, edit.Element);
        if (Elements.IsVisible(c, type, member))
        {
            return c.Text;
        }

        if (member is not null && !c.Diagram.Model.Boxes.Any(b => b.Id == type.Id))
        {
            throw EditFailure.Invalid($"'{edit.Element}' belongs to a hidden type; show the type first.");
        }

        var text = AttributeWriter.RemoveAll(c.Text, owner, a => a is A.Hide);
        var after = EditContext.Create(text, c.Settings, c.Metrics, CancellationToken.None);
        var (_, t2, m2) = Elements.Find(after, edit.Element);
        return Elements.IsVisible(after, t2, m2) ? text : AttributeWriter.Add(text, owner, "Show", null);
    }
}

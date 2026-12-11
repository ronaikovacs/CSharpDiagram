using Csd.Core.Model;

namespace Csd.Core.Editing.Internal;

/// <summary>Resolves type, member and note ids (diagram-contract 3.2) against an <see cref="EditContext"/>.</summary>
internal static class Elements
{
    /// <summary>A declared type or member by id; <see cref="Owner"/> says where its attributes live.</summary>
    public static (Owner Owner, TypeDecl Type, MemberDecl? Member) Find(EditContext c, string id)
    {
        var split = id.IndexOf("::", StringComparison.Ordinal);
        if (split < 0)
        {
            var type = c.Model.FindType(id) ?? throw EditFailure.Invalid($"Unknown element '{id}'.");
            return (new Owner.Type(type.Id), type, null);
        }

        var owner = c.Model.FindType(id[..split]) ?? throw EditFailure.Invalid($"Unknown element '{id}'.");
        // `static T()` and `T()` share an id: the instance constructor is meant (only it can be edited, D-184).
        var member = owner.Members.Where(m => m.Id == id).OrderBy(m => m.Kind == MemberKind.Constructor && m.IsStatic).FirstOrDefault() ?? throw EditFailure.Invalid($"Unknown element '{id}'.");
        return (new Owner.Member(owner.Id, member.Id), owner, member);
    }

    /// <summary>True if the element is drawn: a type with a box, or a listed or edge-drawn member of a drawn type.</summary>
    public static bool IsVisible(EditContext c, TypeDecl type, MemberDecl? member)
    {
        var model = c.Diagram.Model;
        return model.Boxes.Any(b => b.Id == type.Id) && (member is null || model.Hidden.All(h => h.Id != member.Id));
    }

    /// <summary>A note id <c>note:&lt;owner&gt;#&lt;index&gt;</c> → its owner and index among the owner's notes.</summary>
    public static (Owner Owner, string OwnerId, int Index) Note(EditContext c, string id)
    {
        var note = c.Diagram.Model.Notes.FirstOrDefault(n => n.Id == id) ?? throw EditFailure.Invalid($"Unknown note '{id}'.");
        var index = int.Parse(id[(id.LastIndexOf('#') + 1)..], System.Globalization.CultureInfo.InvariantCulture);
        return note.Owner == "file" ? (Owner.FileLevel, "file", index) : (Find(c, note.Owner).Owner, note.Owner, index);
    }
}

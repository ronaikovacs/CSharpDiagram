using Csd.Core.Contracts;
using Csd.Core.Model;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary>File settings edits (diagram-contract 5.2): <c>setTitle</c>, <c>setMemberStyle</c>, <c>setTemplateBoxes</c>, <c>setDependencies</c>, <c>setScope</c>.</summary>
internal static class SettingsHandlers
{
    private static readonly (DependencySourceKind Kind, string Name)[] Sources =
    [
        (DependencySourceKind.Parameter, nameof(DependencySource.Parameter)),
        (DependencySourceKind.ReturnType, nameof(DependencySource.ReturnType)),
        (DependencySourceKind.ConstructorParameter, nameof(DependencySource.ConstructorParameter)),
        (DependencySourceKind.GenericConstraint, nameof(DependencySource.GenericConstraint)),
        (DependencySourceKind.BaseTypeArgument, nameof(DependencySource.BaseTypeArgument)),
        (DependencySourceKind.EventType, nameof(DependencySource.EventType)),
    ];

    public static string SetTitle(SetTitleEdit edit, EditContext c) =>
        string.IsNullOrEmpty(edit.Title)
            ? AttributeWriter.RemoveAll(c.Text, Owner.FileLevel, a => a is A.Title)
            : AttributeWriter.SetFileSetting(c.Text, a => a is A.Title, "Title", AttributeWriter.Literal(edit.Title));

    public static string SetMemberStyle(SetMemberStyleEdit edit, EditContext c) =>
        edit.Style == MemberStyle.Uml
            ? AttributeWriter.RemoveAll(c.Text, Owner.FileLevel, a => a is A.MemberStyle)
            : AttributeWriter.SetFileSetting(c.Text, a => a is A.MemberStyle, "MemberStyle", $"{nameof(MemberStyleKind)}.{nameof(MemberStyleKind.CSharp)}");

    public static string SetTemplateBoxes(SetTemplateBoxesEdit edit, EditContext c) =>
        edit.Shown
            ? AttributeWriter.SetFileSetting(c.Text, a => a is A.ShowTemplateBoxes, "ShowTemplateBoxes", null)
            : AttributeWriter.RemoveAll(c.Text, Owner.FileLevel, a => a is A.ShowTemplateBoxes);

    /// <summary>One file-level <c>ShowDependencies</c>, no file-level <c>HideDependencies</c>; other levels are not touched (D-104).</summary>
    public static string SetDependencies(SetDependenciesEdit edit, EditContext c)
    {
        var text = AttributeWriter.RemoveAll(c.Text, Owner.FileLevel, a => a is A.HideDependencies);
        var names = Sources.Where(s => edit.Sources.Contains(s.Kind)).Select(s => $"{nameof(DependencySource)}.{s.Name}").ToList();
        if (names.Count == 0)
        {
            return AttributeWriter.RemoveAll(text, Owner.FileLevel, a => a is A.ShowDependencies);
        }

        return AttributeWriter.SetFileSetting(text, a => a is A.ShowDependencies, "ShowDependencies", names.Count == Sources.Length ? null : string.Join(" | ", names));
    }

    public static string SetScope(SetScopeEdit edit, EditContext c)
    {
        var text = Patterns(c.Text, edit.Include, a => a is A.Include, "Include");
        return Patterns(text, edit.Exclude, a => a is A.Exclude, "Exclude");
    }

    private static string Patterns(string text, IReadOnlyList<string> patterns, Func<A, bool> match, string name)
    {
        if (patterns.Any(string.IsNullOrWhiteSpace))
        {
            throw EditFailure.Invalid($"{name} patterns must not be empty.");
        }

        return patterns.Count == 0
            ? AttributeWriter.RemoveAll(text, Owner.FileLevel, match)
            : AttributeWriter.SetFileSetting(text, match, name, string.Join(", ", patterns.Select(AttributeWriter.Literal)));
    }
}

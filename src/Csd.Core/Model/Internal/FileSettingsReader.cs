using Microsoft.CodeAnalysis.CSharp.Syntax;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Model.Internal;

/// <summary>Collects the <c>[diagram: …]</c> lists (csd-syntax 2) into <see cref="FileSettings"/>.</summary>
internal static class FileSettingsReader
{
    /// <summary>
    /// Roslyn attaches a <c>[diagram: …]</c> list to the declaration that follows it. Lists on the file's first
    /// namespace or type are file-level; any other gets CSD0001 and is ignored.
    /// </summary>
    public static FileSettings Read(CompilationUnitSyntax root, AttributeReader reader)
    {
        var first = root.Members.FirstOrDefault();
        var lists = new List<AttributeListSyntax>();
        foreach (var list in root.DescendantNodes().OfType<AttributeListSyntax>().Where(l => l.Target?.Identifier.ValueText == AttributeReader.FileTarget))
        {
            if (first is not null && list.Parent == first)
            {
                lists.Add(list);
            }
            else
            {
                reader.WarnMisplaced(list);
            }
        }

        var attributes = reader.ReadTarget(lists, AttributeReader.FileTarget, AttributePlacement.File, "");
        reader.CheckElement(attributes);
        return new FileSettings(
            attributes.OfType<A.Version>().LastOrDefault()?.Value,
            attributes.OfType<A.Title>().LastOrDefault()?.Text,
            [.. attributes.OfType<A.Include>().SelectMany(a => a.Patterns)],
            [.. attributes.OfType<A.Exclude>().SelectMany(a => a.Patterns)],
            attributes.OfType<A.Canvas>().LastOrDefault() is { } canvas ? new Contracts.CanvasSize(canvas.Width, canvas.Height) : null,
            attributes.OfType<A.MemberStyle>().LastOrDefault()?.Style ?? MemberStyleKind.Uml,
            attributes.OfType<A.ShowTypeVisibility>().Any(),
            attributes.OfType<A.ShowTemplateBoxes>().Any(),
            attributes,
            lists);
    }
}

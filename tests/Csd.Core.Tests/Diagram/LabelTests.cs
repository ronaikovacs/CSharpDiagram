using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

public class LabelTests
{
    private static readonly TextMetrics M = TextMetrics.Default;

    private static DiagramModel Build(string body) =>
        DiagramBuilder.Build(CsdParser.Parse($"using Csd;\nusing System.Collections.Generic;\nnamespace S;\n{body}"), M).Model;

    private static Edge EdgeOf(string body) => Build(body).Edges.Single();

    [Fact]
    public void HorizontalEndIntoTheLeftSide()
    {
        var edge = EdgeOf("[Position(100, 100)] class T { [From(Side.Right), To(Side.Left)] private List<L> _lines; } [Position(500, 100)] class L {}");
        var end = edge.Points[^1];

        Assert.Equal(
            [
                new EdgeLabel(LabelRole.RoleName, "- _lines", new Point(end.X - 6, end.Y + M.LineHeight), TextAnchor.End, false, false),
                new EdgeLabel(LabelRole.Multiplicity, "*", new Point(end.X - 6, end.Y - 6), TextAnchor.End, false, false),
            ],
            edge.Labels);
    }

    [Fact]
    public void HorizontalEndIntoTheRightSide()
    {
        var edge = EdgeOf("[Position(500, 100)] class T { [From(Side.Left), To(Side.Right)] public L L { get; } } [Position(100, 100)] class L {}");
        var end = edge.Points[^1];

        Assert.All(edge.Labels, l => Assert.Equal((TextAnchor.Start, end.X + 6), (l.Anchor, l.Position.X)));
    }

    [Fact]
    public void VerticalEndsPutTheRoleNameLeftAndTheMultiplicityRight()
    {
        var down = EdgeOf("[Position(100, 100)] class T { [From(Side.Bottom), To(Side.Top)] public L? L { get; } } [Position(100, 400)] class L {}");
        var end = down.Points[^1];
        Assert.Equal(new Point(end.X - 6, end.Y - 6), down.Labels[0].Position);
        Assert.Equal((TextAnchor.Start, new Point(end.X + 6, end.Y - 6), "0..1"), (down.Labels[1].Anchor, down.Labels[1].Position, down.Labels[1].Text));

        var up = EdgeOf("[Position(100, 400)] class T { [From(Side.Top), To(Side.Bottom)] public L L { get; } } [Position(100, 100)] class L {}");
        Assert.Equal(up.Points[^1].Y + M.LineHeight, up.Labels[0].Position.Y);
    }

    [Fact]
    public void LabelMovesTheRoleName()
    {
        var edge = EdgeOf("[Position(100, 100)] class T { [From(Side.Right), To(Side.Left), Label(\"lines\", -20, -12)] public L L { get; } } [Position(500, 100)] class L {}");
        var (start, end) = (edge.Points[0], edge.Points[^1]);

        var role = edge.Labels.Single(l => l.Role == LabelRole.RoleName);
        Assert.Equal(new EdgeLabel(LabelRole.RoleName, "lines", new Point(((start.X + end.X) / 2) - 20, start.Y - 12), TextAnchor.Start, false, true), role);
    }

    [Fact]
    public void OwnerMultiplicityAtTheSourceEnd()
    {
        var edge = EdgeOf("[Position(100, 100)] class T { [Composition(\"1..*\", \"1\"), From(Side.Right), To(Side.Left)] public List<L> L { get; } } [Position(500, 100)] class L {}");
        var start = edge.Points[0];

        Assert.Equal("1..*", edge.Labels.Single(l => l.Role == LabelRole.Multiplicity).Text);
        Assert.Equal(new EdgeLabel(LabelRole.OwnerMultiplicity, "1", new Point(start.X + 6, start.Y - 6), TextAnchor.Start, false, false), edge.Labels.Single(l => l.Role == LabelRole.OwnerMultiplicity));
    }

    [Fact]
    public void StaticRoleNameIsUnderlined()
    {
        var edge = EdgeOf("[Position(100, 100)] class T { public static L Default { get; } } [Position(500, 100)] class L {}");

        Assert.True(edge.Labels.Single(l => l.Role == LabelRole.RoleName).Underline);
    }

    [Fact]
    public void QualifierBoxSitsAgainstTheOwner()
    {
        var edge = EdgeOf("[Position(100, 100)] class T { [From(Side.Right), To(Side.Left)] public Dictionary<string, L> ByName { get; } } [Position(500, 100)] class L {}");
        var start = edge.Points[0];

        var q = Assert.IsType<Qualifier>(edge.Qualifier);
        Assert.Equal("key : string", q.Text);
        var (w, h) = ((12 * M.CharWidth) + (2 * M.Padding), M.LineHeight + (M.Padding / 2));
        Assert.Equal(new Rect(start.X, start.Y - (h / 2), w, h), q.Bounds);
    }

    [Fact]
    public void NoteOnAMemberEdgeConnectsToTheRoleName()
    {
        var model = Build("[Position(100, 100)] class T { [Note(\"m\", 600, 200), From(Side.Right), To(Side.Left)] public L L { get; } } [Position(500, 100)] class L {}");
        var role = model.Edges.Single().Labels.Single(l => l.Role == LabelRole.RoleName);

        var start = model.Notes.Single().Connector![0];
        Assert.InRange(start.X, role.Position.X - 60, role.Position.X + 60);
        Assert.InRange(start.Y, role.Position.Y - M.FontSize - 1, role.Position.Y + M.LineHeight);
    }

    [Fact]
    public void BoundsCoverEverythingDrawn()
    {
        var model = Build("[Position(100, 100), Note(\"n\", 0, -80)] class T { [From(Side.Top), Draw(40, -200), To(Side.Left)] public L L { get; } } [Position(500, 300)] class L {}");

        var b = model.Bounds;
        var inside = model.Boxes.Select(x => x.Bounds).Concat(model.Notes.Select(n => n.Bounds));
        Assert.All(inside, r => Assert.True(r.X >= b.X && r.Y >= b.Y && r.X + r.Width <= b.X + b.Width + 1e-9 && r.Y + r.Height <= b.Y + b.Height + 1e-9, $"{r} outside {b}"));
        Assert.All(model.Edges.SelectMany(e => e.Points), p => Assert.True(p.X >= b.X && p.Y >= b.Y, $"{p} outside {b}"));
        Assert.Equal(new Rect(0, 0, 0, 0), Build("").Bounds);
    }
}

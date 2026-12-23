using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

public class LabelTests
{
    private static readonly TextMetrics M = TextMetrics.Default;

    private static DiagramModel Build(string body) =>
        DiagramBuilder.Build(CsdParser.Parse($"using Csd;\nusing System.Collections.Generic;\n[diagram: Version(\"0.1\")]\nnamespace S;\n{body}"), M).Model;

    private static Edge EdgeOf(string body) => Build(body).Edges.Single();

    [Fact]
    public void HorizontalEndIntoTheLeftSide()
    {
        var edge = EdgeOf("[Position(100, 100)] class T { [From(Side.Right), To(Side.Left)] private List<L> _lines; } [Position(500, 100)] class L {}");
        var end = edge.Points[^1];

        Assert.Equal(
            [
                // Past the association's arrow head (10 long, D-185).
                new EdgeLabel(LabelRole.RoleName, "- _lines", new Point(end.X - 16, end.Y + M.LineHeight), TextAnchor.End, false, false),
                new EdgeLabel(LabelRole.Multiplicity, "*", new Point(end.X - 16, end.Y - 6), TextAnchor.End, false, false),
            ],
            edge.Labels);
    }

    [Fact]
    public void HorizontalEndIntoTheRightSide()
    {
        var edge = EdgeOf("[Position(500, 100)] class T { [From(Side.Left), To(Side.Right)] public L L { get; } } [Position(100, 100)] class L {}");
        var end = edge.Points[^1];

        Assert.All(edge.Labels, l => Assert.Equal((TextAnchor.Start, end.X + 16), (l.Anchor, l.Position.X)));
    }

    [Fact]
    public void TheOwnerEndIsNotShifted()
    {
        var edge = EdgeOf("[Position(100, 100)] class T { [Association(\"*\", \"0..1\"), From(Side.Right), To(Side.Left)] public List<L> L { get; } } [Position(500, 100)] class L {}");

        Assert.Equal(edge.Points[0].X + 6, edge.Labels.Single(l => l.Role == LabelRole.OwnerMultiplicity).Position.X);
    }

    [Fact]
    public void WithoutAnArrowHeadLabelsStayAtTheBorder()
    {
        var edge = EdgeOf("[Position(100, 100)] class T { [Composition, From(Side.Right), To(Side.Left)] public List<L> L { get; } } [Position(500, 100)] class L {}");

        Assert.All(edge.Labels, l => Assert.Equal(edge.Points[^1].X - 6, l.Position.X));
    }

    [Fact]
    public void ADerivedOneIsNotShownAnExplicitOneIs()
    {
        // D-186.
        Assert.DoesNotContain(EdgeOf("class T { public L L { get; } } class L {}").Labels, l => l.Role == LabelRole.Multiplicity);
        Assert.Contains(EdgeOf("class T { [Aggregation(\"1\")] public L L { get; } } class L {}").Labels, l => l.Role == LabelRole.Multiplicity && l.Text == "1");
    }

    [Fact]
    public void VerticalEndsPutTheRoleNameLeftAndTheMultiplicityRight()
    {
        var down = EdgeOf("[Position(100, 100)] class T { [From(Side.Bottom), To(Side.Top)] public L? L { get; } } [Position(100, 400)] class L {}");
        var end = down.Points[^1];
        Assert.Equal(new Point(end.X - 6, end.Y - 16), down.Labels[0].Position);
        Assert.Equal((TextAnchor.Start, new Point(end.X + 6, end.Y - 16), "0..1"), (down.Labels[1].Anchor, down.Labels[1].Position, down.Labels[1].Text));

        var up = EdgeOf("[Position(100, 400)] class T { [From(Side.Top), To(Side.Bottom)] public L L { get; } } [Position(100, 100)] class L {}");
        Assert.Equal(up.Points[^1].Y + M.LineHeight + 10, up.Labels[0].Position.Y);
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
    public void Format02LabelShowsTheMemberName()
    {
        var text = "using Csd;\nnamespace S;\n[Position(100, 100)] class T { [From(Side.Right), To(Side.Left), Label(-20, -12)] public L L { get; } } [Position(500, 100)] class L {}";
        var edge = DiagramBuilder.Build(CsdParser.Parse(text), M).Model.Edges.Single();

        var role = edge.Labels.Single(l => l.Role == LabelRole.RoleName);
        Assert.Equal(("+ L", true), (role.Text, role.Moved));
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
        Assert.Equal(["key : string"], q.Lines);
        var (w, h) = ((12 * M.CharWidth) + (2 * M.Padding), M.LineHeight + (M.Padding / 2));
        Assert.Equal(new Rect(start.X, start.Y - (h / 2), w, h), q.Bounds);
    }

    [Theory]
    [InlineData("Side.Right", "Side.Left", 500, 100)]
    [InlineData("Side.Bottom", "Side.Top", 100, 400)]
    [InlineData("Side.Top", "Side.Bottom", 100, -300)]
    [InlineData("Side.Left", "Side.Right", -300, 100)]
    [InlineData("Side.Bottom", "Side.Top", 100, 200)]
    [InlineData("Side.Top", "Side.Bottom", 100, 0)]
    [InlineData("Side.Right", "Side.Left", 260, 100)]
    [InlineData("Side.Left", "Side.Right", -60, 100)]
    public void SeveralQualifiersShareOneBoxClearOfTheLabels(string from, string to, int x, int y)
    {
        var edge = EdgeOf($"[Position(100, 100)] class T {{ [Composition(\"1\", \"1\"), From({from}), To({to})] public Dictionary<(string idA, int idB), L> ById {{ get; }} }} [Position({x}, {y})] class L {{}}");

        var q = edge.Qualifier!;
        Assert.Equal(["idA : string", "idB : int"], q.Lines);
        Assert.Equal(((12 * M.CharWidth) + (2 * M.Padding), (2 * M.LineHeight) + (M.Padding / 2)), (q.Bounds.Width, q.Bounds.Height));
        Assert.Equal(3, edge.Labels.Count);
        var placer = new Csd.Core.Diagram.Internal.LabelPlacer(new Csd.Core.Diagram.Internal.TextMeasurer(M));
        Assert.All(edge.Labels.Select(placer.Bounds), l => Assert.False(
            l.X < q.Bounds.X + q.Bounds.Width && q.Bounds.X < l.X + l.Width && l.Y < q.Bounds.Y + q.Bounds.Height && q.Bounds.Y < l.Y + l.Height));
    }

    [Fact]
    public void OwnerMultiplicityGoesBeyondTheQualifier()
    {
        var edge = EdgeOf("[Position(100, 100)] class T { [Composition(\"1\", \"1\"), From(Side.Right), To(Side.Left)] public Dictionary<string, L> ByName { get; } } [Position(500, 100)] class L {}");
        var q = edge.Qualifier!.Bounds;

        var owner = edge.Labels.Single(l => l.Role == LabelRole.OwnerMultiplicity);
        Assert.Equal((q.X + q.Width + 6, TextAnchor.Start), (owner.Position.X, owner.Anchor));
    }

    [Fact]
    public void NoteOnAMemberEdgeConnectsToTheRoleName()
    {
        var model = Build("[Position(100, 100)] class T { [Note(\"m\", 600, 200), From(Side.Right), To(Side.Left)] public L L { get; } } [Position(500, 100)] class L {}");
        var role = model.Edges.Single().Labels.Single(l => l.Role == LabelRole.RoleName);

        var start = model.Notes.Single().Connector![0];
        var width = role.Text.Length * M.CharWidth;
        var (x0, y0) = (role.Anchor == TextAnchor.End ? role.Position.X - width : role.Position.X, role.Position.Y - M.FontSize);
        var (x1, y1) = (x0 + width, y0 + M.FontSize + ((M.LineHeight - M.FontSize) / 2));
        var onX = Math.Abs(start.X - x0) < 1e-6 || Math.Abs(start.X - x1) < 1e-6;
        var onY = Math.Abs(start.Y - y0) < 1e-6 || Math.Abs(start.Y - y1) < 1e-6;
        Assert.True((onX && start.Y >= y0 - 1e-6 && start.Y <= y1 + 1e-6) || (onY && start.X >= x0 - 1e-6 && start.X <= x1 + 1e-6), $"{start} not on the role name's border");
    }

    [Fact]
    public void BoundsCoverEverythingDrawn()
    {
        var model = Build("[Position(100, 100), Note(\"n\", 0, -80)] class T { [From(Side.Top), Draw(40, -200), To(Side.Left)] public L L { get; } } [Position(500, 300)] class L {}");

        var b = model.Bounds;
        var inside = model.Boxes.Select(x => x.Bounds).Concat(model.Notes.Select(n => n.Bounds));
        Assert.All(inside, r => Assert.True(r.X >= b.X && r.Y >= b.Y && r.X + r.Width <= b.X + b.Width + 1e-9 && r.Y + r.Height <= b.Y + b.Height + 1e-9, $"{r} outside {b}"));
        Assert.All(model.Edges.SelectMany(e => e.Points), p => Assert.True(p.X >= b.X && p.Y >= b.Y && p.X <= b.X + b.Width && p.Y <= b.Y + b.Height, $"{p} outside {b}"));
        Assert.All(model.Edges.SelectMany(e => e.Labels), l => Assert.True(l.Position.X >= b.X && l.Position.Y >= b.Y && l.Position.X <= b.X + b.Width && l.Position.Y <= b.Y + b.Height, $"{l} outside {b}"));
        Assert.Equal(new Rect(0, 0, 0, 0), Build("").Bounds);
    }
}

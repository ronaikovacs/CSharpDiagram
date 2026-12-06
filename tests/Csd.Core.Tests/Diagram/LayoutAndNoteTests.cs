using System.Text.Json;
using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

public class LayoutAndNoteTests
{
    private static readonly TextMetrics M = TextMetrics.Default;

    private static DiagramModel Build(string body, string file = "") =>
        DiagramBuilder.Build(CsdParser.Parse($"using Csd;\n{file}\nnamespace S;\n{body}"), M).Model;

    private static bool Overlap(Rect a, Rect b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    private static bool OnBorder(Point p, Rect r) =>
        (p.X >= r.X - 1e-9 && p.X <= r.X + r.Width + 1e-9 && (Math.Abs(p.Y - r.Y) < 1e-9 || Math.Abs(p.Y - (r.Y + r.Height)) < 1e-9)) ||
        (p.Y >= r.Y - 1e-9 && p.Y <= r.Y + r.Height + 1e-9 && (Math.Abs(p.X - r.X) < 1e-9 || Math.Abs(p.X - (r.X + r.Width)) < 1e-9));

    // --- Layout --------------------------------------------------------------------------------

    [Fact]
    public void PositionedBoxesStay()
    {
        var box = Build("[Position(300, 120)] class T {}").Boxes.Single();

        Assert.Equal((300.0, 120.0, true), (box.Bounds.X, box.Bounds.Y, box.Positioned));
    }

    [Fact]
    public void UnpositionedBoxesFillGridCellsInFileOrder()
    {
        var boxes = Build("class A {} class B {} class C {} class D {}").Boxes;

        var cellWidth = boxes.Max(b => b.Bounds.Width) + 60;
        var cellHeight = boxes.Max(b => b.Bounds.Height) + 60;
        Assert.Equal([(40, 40), (40 + cellWidth, 40), (40, 40 + cellHeight), (40 + cellWidth, 40 + cellHeight)], boxes.Select(b => (b.Bounds.X, b.Bounds.Y)));
    }

    [Fact]
    public void NothingOverlapsAndPlacementIsDeterministic()
    {
        const string body = """
            [Position(40, 40)] class P {}
            [Note("Attached note", 0, 60)] class A { int a; }
            class B { int b; string c; }
            class C {}
            class D {}
            class E {}
            """;
        const string file = "[diagram: Note(\"Free note\", 150, 40)]";
        var model = Build(body, file);
        var rects = model.Boxes.Select(b => b.Bounds).Concat(model.Notes.Select(n => n.Bounds)).ToList();

        for (var i = 0; i < rects.Count; i++)
        {
            for (var j = i + 1; j < rects.Count; j++)
            {
                Assert.False(Overlap(rects[i], rects[j]), $"{rects[i]} overlaps {rects[j]}");
            }
        }

        Assert.Equal(model, Build(body, file), new JsonEquality());
    }

    // --- Notes ---------------------------------------------------------------------------------

    [Fact]
    public void NoteIdsTextsAndSizes()
    {
        var model = Build(
            "[Position(100, 100), Note(\"a\", 0, -50), Note(\"two\\nlines\", 300, 0)] class T { [Note(\"m\", 300, 80)] int x; } [Hide, Note(\"gone\", 0, 0)] class H {}",
            "[diagram: Note(\"free\", 500, 500)]");

        Assert.Equal(["note:S.T#0", "note:S.T#1", "note:S.T::x#0", "note:file#0"], model.Notes.Select(n => n.Id));
        Assert.Equal(["S.T", "S.T", "S.T::x", "file"], model.Notes.Select(n => n.Owner));
        var two = model.Notes[1];
        Assert.Equal(new Rect(400, 100, (5 * M.CharWidth) + (2 * M.Padding), (2 * M.LineHeight) + M.Padding), two.Bounds);
        Assert.Equal("two\nlines", two.Text);
        Assert.Null(model.Notes[3].Connector);
        Assert.Equal(new Rect(500, 500, (4 * M.CharWidth) + (2 * M.Padding), M.LineHeight + M.Padding), model.Notes[3].Bounds);
    }

    [Fact]
    public void ConnectorsRunBetweenBorders()
    {
        var model = Build("""
            [Position(100, 100), Note("above", 0, -60), Note("right", 300, 0), Note("diagonal", 400, 300), Note("inside", 2, 2)]
            class T { int a; [Note("member", -200, 0)] int b; }
            """);
        var box = model.Boxes.Single().Bounds;

        foreach (var note in model.Notes.Where(n => n.Text != "inside"))
        {
            var connector = Assert.IsAssignableFrom<IReadOnlyList<Point>>(note.Connector);
            Assert.Equal(2, connector.Count);
            Assert.True(OnBorder(connector[0], box), $"{note.Text}: {connector[0]} not on {box}");
            Assert.True(OnBorder(connector[1], note.Bounds), $"{note.Text}: {connector[1]} not on {note.Bounds}");
        }

        Assert.Null(model.Notes.Single(n => n.Text == "inside").Connector);
        var above = model.Notes.Single(n => n.Text == "above").Connector!;
        Assert.Equal(above[0].X, above[1].X);
    }

    [Fact]
    public void MemberNoteBesideTheBoxStartsAtTheMemberLine()
    {
        var model = Build("[Position(300, 100)] class T { int a; [Note(\"m\", -100, 0)] int b; }");
        var box = model.Boxes.Single();
        var line = box.Compartments.Single().Lines[1];

        var connector = model.Notes.Single().Connector!;
        Assert.Equal(new Point(300, 100 + line.Baseline - (M.LineHeight / 2)), connector[0]);
    }

    [Theory]
    [InlineData("[Position(100, 100), Size(80, 40)] class T { int a; int b; [Note(\"m\", 200, 0)] int c; }")]
    [InlineData("[Position(100, 100), Collapsed] class T { [Note(\"m\", 200, 0)] int c; }")]
    [InlineData("[Position(100, 100)] class T { [Note(\"m\", 300, 200)] int c; }")]
    [InlineData("[Position(100, 100)] class T { [Note(\"m\", 300, 0)] L l; } [Position(600, 600)] class L {}")]
    [InlineData("[Position(100, 100), Note(\"edge\", 50, 46)] class T { }")]
    public void ConnectorEndsStayOnBorders(string body)
    {
        var model = Build(body);
        var box = model.Boxes.First().Bounds;
        var connector = model.Notes.Single().Connector!;

        Assert.True(OnBorder(connector[0], box), $"{connector[0]} not on {box}");
        Assert.True(OnBorder(connector[^1], model.Notes.Single().Bounds));
        Assert.NotEqual(connector[0], connector[^1]);
    }

    [Fact]
    public void HiddenMemberDropsItsNote()
    {
        Assert.Empty(Build("class T { [Hide, Note(\"m\", 0, 0)] int a; }").Notes);
    }

    [Fact]
    public void AbstractFactoryNotesMatchTheFixture()
    {
        var model = DiagramBuilder.Build(CsdParser.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.csd"))), M).Model;
        using var json = JsonDocument.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.model.json")));
        var expected = json.RootElement.GetProperty("model").GetProperty("notes").EnumerateArray().ToList();

        Assert.Equal(expected.Select(e => e.GetProperty("id").GetString()), model.Notes.Select(n => n.Id));
        foreach (var (e, note) in expected.Zip(model.Notes))
        {
            var bounds = e.GetProperty("bounds");
            Assert.Equal((bounds.GetProperty("x").GetDouble(), bounds.GetProperty("y").GetDouble()), (note.Bounds.X, note.Bounds.Y));
            Assert.Equal(e.GetProperty("text").GetString(), note.Text);
            Assert.Equal(e.GetProperty("owner").GetString(), note.Owner);
            Assert.Equal(e.TryGetProperty("connector", out _), note.Connector is not null);
        }

        Assert.All(model.Boxes, b => Assert.True(b.Positioned));
    }

    private sealed class JsonEquality : IEqualityComparer<DiagramModel>
    {
        public bool Equals(DiagramModel? x, DiagramModel? y) => JsonSerializer.Serialize(x) == JsonSerializer.Serialize(y);

        public int GetHashCode(DiagramModel obj) => 0;
    }
}

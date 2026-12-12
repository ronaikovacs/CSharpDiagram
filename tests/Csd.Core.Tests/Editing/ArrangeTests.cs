using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary>T-0110: the layered auto-arrange.</summary>
public class ArrangeTests
{
    // Base types and an association, placed badly: derived types above their base, all in one row.
    private const string Text = """
        using Csd;
        namespace S;

        [Position(0, 0)]
        public class Cat : Animal { }

        [Position(150, 0)]
        public class Dog : Animal { private Bone _bone; }

        [Position(300, 0)]
        public abstract class Animal { }

        [Position(450, 0)]
        public class Bone { }

        [Position(600, 0)]
        public class Lonely { }
        """;

    private static Dictionary<string, Rect> Boxes(string text) =>
        DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default).Model.Boxes.ToDictionary(b => b.Id[2..], b => b.Bounds);

    [Fact]
    public void BaseTypesEndAboveTheirDerivedTypesAndNothingOverlaps()
    {
        var boxes = Boxes(Apply(Text, new ArrangeEdit()));
        Assert.True(boxes["Animal"].Y + boxes["Animal"].Height <= boxes["Cat"].Y);
        Assert.True(boxes["Animal"].Y + boxes["Animal"].Height <= boxes["Dog"].Y);
        var list = boxes.Values.ToList();
        for (var i = 0; i < list.Count; i++)
        {
            for (var j = i + 1; j < list.Count; j++)
            {
                var (a, b) = (list[i], list[j]);
                Assert.False(a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height, $"{a} overlaps {b}");
            }
        }

        // The arranged set keeps its top-left corner.
        Assert.Equal(0, boxes.Values.Min(r => r.X));
        Assert.Equal(0, boxes.Values.Min(r => r.Y));
    }

    [Fact]
    public void PositionsAreWholeNumbersAndOnTheGridWhenThereIsOne()
    {
        foreach (var grid in new[] { 20d, 50d, 75d })
        {
            var boxes = Boxes(Apply(Text, new ArrangeEdit(), Settings with { Grid = grid })).Values.ToList();
            foreach (var r in boxes)
            {
                Assert.Equal(0, r.X % grid);
                Assert.Equal(0, r.Y % grid);
            }

            // Snapping each corner never makes boxes overlap.
            Assert.DoesNotContain(boxes, a => boxes.Any(b => a != b && a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height));
        }
    }

    [Fact]
    public void ASelectionKeepsItsCornerAndOtherBoxesStay()
    {
        var before = Boxes(Text);
        var after = Boxes(Apply(Text, new ArrangeEdit(["S.Cat", "S.Animal"])));
        Assert.Equal(before["Dog"], after["Dog"]);
        Assert.Equal(before["Bone"], after["Bone"]);
        Assert.Equal(before["Lonely"], after["Lonely"]);
        Assert.Equal(0, Math.Min(after["Cat"].X, after["Animal"].X));
        Assert.Equal(0, Math.Min(after["Cat"].Y, after["Animal"].Y));
        Assert.True(after["Animal"].Y < after["Cat"].Y);
    }

    [Fact]
    public void RoutesAndAnchorsOfTouchingLinesAreReset()
    {
        const string text = """
            using Csd;
            namespace S;

            [Position(0, 0)]
            [From<Base>(Side.Top, 0.5), Draw<Base>(30), To<Base>(Side.Bottom, 0.5)]
            public class Derived : Base { }

            [Position(0, 200)]
            public class Base { }
            """;

        var result = Apply(text, new ArrangeEdit());
        Assert.True(!result.Contains("From<Base>", StringComparison.Ordinal), result);
        Assert.DoesNotContain("Draw<Base>", result, StringComparison.Ordinal);
        Assert.DoesNotContain("To<Base>", result, StringComparison.Ordinal);
    }

    [Fact]
    public void TheResultIsDeterministicAndAnUnknownBoxFails()
    {
        Assert.Equal(Apply(Text, new ArrangeEdit()), Apply(Text, new ArrangeEdit()));
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new ArrangeEdit(["S.Nope"])).Code);
    }
}

using System.Text;
using Csd.Core.Editing.Internal;

namespace Csd.Core.Tests.Editing;

public class TextDiffTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("a", "b")]
    [InlineData("a\nb\nc\n", "a\nB\nc\n")]
    [InlineData("a\nb\nc", "a\nc")]
    [InlineData("a\nc", "a\nb\nc")]
    [InlineData("a\r\nb\r\n", "x\r\na\r\nb\r\ny\r\n")]
    [InlineData("same", "same")]
    public void EditsTurnTheOriginalIntoTheFinalText(string original, string final)
    {
        Assert.Equal(final, EditTestKit.ApplyEdits(original, TextDiff.Edits(original, final)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void RandomChangesRoundTrip(int seed)
    {
        var random = new Random(seed);
        var lines = Enumerable.Range(0, 40).Select(i => $"line {random.Next(8)}").ToList();
        var original = string.Join("\n", lines);
        var changed = new List<string>(lines);
        for (var k = 0; k < 6; k++)
        {
            var at = random.Next(changed.Count);
            switch (random.Next(3))
            {
                case 0: changed.RemoveAt(at); break;
                case 1: changed.Insert(at, $"new {k}"); break;
                default: changed[at] += " changed"; break;
            }
        }

        var final = string.Join("\n", changed);
        var edits = TextDiff.Edits(original, final);
        Assert.Equal(final, EditTestKit.ApplyEdits(original, edits));
    }

    [Fact]
    public void AnEditIsTrimmedToTheChangedCharacters()
    {
        var edit = Assert.Single(TextDiff.Edits("[Position(10, 20)] class T", "[Position(300, 20)] class T"));

        Assert.Equal((0, 10, 0, 11, "30"), (edit.Range.Start.Line, edit.Range.Start.Character, edit.Range.End.Line, edit.Range.End.Character, edit.NewText));
    }
}

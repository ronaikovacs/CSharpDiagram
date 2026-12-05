using System.Text.Json;
using System.Text.Json.Nodes;
using Csd.Core.Contracts;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Tests.Contracts;

public class ContractJsonTests
{
    private static string Write<T>(T value) => JsonSerializer.Serialize(value, ContractJson.Options);

    private static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, ContractJson.Options)!;

    private static void AssertJson(string expected, string actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)), $"Expected {expected}, got {actual}");

    [Fact]
    public void PointRoundTrips()
    {
        var json = Write(new Point(1.5, -2));
        AssertJson("""{"x":1.5,"y":-2}""", json);
        Assert.Equal(new Point(1.5, -2), Read<Point>(json));
    }

    [Fact]
    public void RectRoundTrips()
    {
        var json = Write(new Rect(10, 20, 30, 40));
        AssertJson("""{"x":10,"y":20,"width":30,"height":40}""", json);
        Assert.Equal(new Rect(10, 20, 30, 40), Read<Rect>(json));
    }

    [Theory]
    [InlineData(Side.Top, "top")]
    [InlineData(Side.Right, "right")]
    [InlineData(Side.Bottom, "bottom")]
    [InlineData(Side.Left, "left")]
    public void SideIsACamelCaseString(Side side, string expected)
    {
        Assert.Equal($"\"{expected}\"", Write(side));
        Assert.Equal(side, Read<Side>($"\"{expected}\""));
    }

    [Fact]
    public void TextEditRoundTripsWithRangeAndPositions()
    {
        var edit = new TextEdit(new Range(new Position(3, 4), new Position(3, 9)), "Size(10, 20)");
        var json = Write(edit);
        AssertJson("""{"range":{"start":{"line":3,"character":4},"end":{"line":3,"character":9}},"newText":"Size(10, 20)"}""", json);
        Assert.Equal(edit, Read<TextEdit>(json));
    }

    [Fact]
    public void PropertyOrderInTheInputDoesNotMatter()
    {
        Assert.Equal(new Position(1, 2), Read<Position>("""{"character":2,"line":1}"""));
    }

    [Fact]
    public void UnknownPropertyIsRejected()
    {
        Assert.Throws<JsonException>(() => Read<Point>("""{"x":1,"y":2,"z":3}"""));
    }

    [Fact]
    public void MissingRequiredPropertyIsRejected()
    {
        Assert.Throws<JsonException>(() => Read<Point>("""{"x":1}"""));
    }

    [Fact]
    public void NullForNonNullablePropertyIsRejected()
    {
        Assert.Throws<JsonException>(() => Read<TextEdit>("""{"range":{"start":{"line":0,"character":0},"end":{"line":0,"character":0}},"newText":null}"""));
    }

    [Fact]
    public void PropertyNameInAnotherCaseIsRejected()
    {
        Assert.Throws<JsonException>(() => Read<Point>("""{"X":1,"Y":2}"""));
    }

    [Fact]
    public void NumberInAStringIsRejected()
    {
        Assert.Throws<JsonException>(() => Read<Point>("""{"x":"1","y":2}"""));
    }

    [Fact]
    public void IntegerEnumValueIsRejected()
    {
        Assert.Throws<JsonException>(() => Read<Side>("1"));
    }

    [Fact]
    public void OptionsAreReadOnly()
    {
        Assert.True(ContractJson.Options.IsReadOnly);
    }
}

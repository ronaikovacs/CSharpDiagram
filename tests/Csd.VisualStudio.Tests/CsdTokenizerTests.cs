using Csd.VisualStudio.Code;

namespace Csd.VisualStudio.Tests;

/// <summary>The colouring lexer of the code view (T-0136).</summary>
public sealed class CsdTokenizerTests
{
    [Theory]
    [InlineData("public sealed class A { }", "Keyword:public Keyword:sealed Keyword:class Type:A")]
    [InlineData("int x = 42; // the answer", "Keyword:int Number:42 Comment:// the answer")]
    [InlineData("/* a\nb */ void", "Comment:/* a\nb */ Keyword:void")]
    [InlineData("string s = \"a \\\" b\";", "Keyword:string String:\"a \\\" b\"")]
    [InlineData("var p = @\"C:\\x \"\"q\"\"\";", "Keyword:var String:@\"C:\\x \"\"q\"\"\"")]
    [InlineData("var r = \"\"\"\nraw \" text\n\"\"\";", "Keyword:var String:\"\"\"\nraw \" text\n\"\"\"")]
    [InlineData("var i = $\"{a} b\";", "Keyword:var String:$\"{a} b\"")]
    [InlineData("char c = '\\'';", "Keyword:char String:'\\''")]
    [InlineData("[Layout(1, 2), Note(\"x\")] class", "Attribute:Layout Number:1 Number:2 Attribute:Note String:\"x\" Keyword:class")]
    [InlineData("int[] a = b[0];", "Keyword:int Number:0")]
    [InlineData("double d = 1.5e3; int x2 = 3;", "Keyword:double Number:1.5e3 Keyword:int Number:3")]
    [InlineData("@class Classy", "Type:@class")]
    [InlineData("public sealed class Shape : IDrawable, IComparable<Shape> { }", "Keyword:public Keyword:sealed Keyword:class Type:Shape Type:IDrawable Type:IComparable Type:Shape")]
    [InlineData("public Color Fill { get; set; }", "Keyword:public Type:Color Keyword:get Keyword:set")]
    [InlineData("List<Shape>? items = new List<Shape>();", "Type:List Type:Shape Keyword:new Type:List Type:Shape")]
    [InlineData("Shape[] all; Shape? one;", "Type:Shape Type:Shape")]
    [InlineData("void Draw(Canvas canvas, int size) => canvas.Paint(size);", "Keyword:void Method:Draw Type:Canvas Keyword:int Method:Paint")]
    [InlineData("x = typeof(Shape); y = nameof(Circle);", "Keyword:typeof Type:Shape Keyword:nameof Type:Circle")]
    [InlineData("var c = a < b ? x : y; if (n << 2 <= m) { }", "Keyword:var Keyword:if Number:2")]
    [InlineData("int Size { get; } = flag ? 1 : 2;", "Keyword:int Keyword:get Number:1 Number:2")]
    [InlineData("x = List<", "")]
    [InlineData("enum E { A, // c\n B, /* x */ C }", "Keyword:enum Type:E EnumMember:A Comment:// c EnumMember:B Comment:/* x */ EnumMember:C")]
    [InlineData("T Gen<T>(T x) => Make<List<T>>();", "Type:T Method:Gen Type:T Type:T Method:Make Type:List Type:T")]
    [InlineData("Paint /* now */ (1);", "Method:Paint Comment:/* now */ Number:1")]
    [InlineData("public enum Side { Top, Bottom = 2, [Obsolete] Left }", "Keyword:public Keyword:enum Type:Side EnumMember:Top EnumMember:Bottom Number:2 Attribute:Obsolete EnumMember:Left")]
    [InlineData("class Shape { public Shape(int x) { } void Draw() => Paint(this); }", "Keyword:class Type:Shape Keyword:public Type:Shape Keyword:int Keyword:void Method:Draw Method:Paint Keyword:this")]
    [InlineData("canvas.Paint(size); var s = new Shape(1);", "Method:Paint Keyword:var Keyword:new Type:Shape Number:1")]
    [InlineData("[Draw<Shape>(Kind.Arrow)] class A { }", "Attribute:Draw Type:Shape Keyword:class Type:A")]
    public void Colours(string text, string expected)
    {
        var tokens = CsdTokenizer.Tokenize(text).Select(t => $"{t.Kind}:{text.Substring(t.Start, t.Length)}");
        Assert.Equal(expected, string.Join(" ", tokens));
    }

    [Fact]
    public void Unclosed_strings_and_comments_end_at_the_line_or_the_text()
    {
        Assert.Equal([new CsdToken(0, 3, CsdTokenKind.String), new CsdToken(4, 3, CsdTokenKind.Keyword)], CsdTokenizer.Tokenize("\"ab\nint"));
        Assert.Equal([new CsdToken(0, 5, CsdTokenKind.Comment)], CsdTokenizer.Tokenize("/* ab"));
    }

    [Fact]
    public void The_whole_example_is_coloured_without_failing()
    {
        var text = File.ReadAllText(Path.Combine(PackagingTests.RepoRootPath, "examples", "AbstractFactory", "AbstractFactory.csd"));
        var tokens = CsdTokenizer.Tokenize(text);
        Assert.Contains(tokens, t => t.Kind == CsdTokenKind.Keyword);
        Assert.Contains(tokens, t => t.Kind == CsdTokenKind.Attribute);
        Assert.All(tokens, t => Assert.True(t.Start >= 0 && t.Length > 0 && t.Start + t.Length <= text.Length));
    }
}

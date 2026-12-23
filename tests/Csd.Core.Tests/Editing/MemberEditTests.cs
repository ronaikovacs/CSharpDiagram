using Csd.Core.Contracts;
using Csd.Core.Editing;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>renameMember</c> and <c>setMultiplicity</c> (diagram-contract 5.2, T-0076).</summary>
public class MemberEditTests
{
    private const string Text = """
        using Csd;
        [diagram: Version("0.1")]
        namespace S;

        public class Order
        {
            [Composition("1..*", "1"), Label("lines", 4, -12)]
            [Note("Order lines", 10, 10)]
            private List<Line> _lines = [];
            public Customer? Buyer { get; set; }
            public Line[] Extra;
            public Dictionary<string, Line> ByCode { get; } = [];
            public int Count;
            public Line[,] Grid;
            public Nullable<int> Maybe;
            public System.Collections.Generic.List<Line>? Qualified;
            public event EventHandler? Changed;
            public void Submit() { }
            public class Nested { }
        }

        public class Line { }
        public class Customer { }
        public record Point(int X);
        public class Box<T> { public T _x; }
        """;

    [Fact]
    public void RenameChangesTheIdentifierAndTheLabelText()
    {
        var expected = Text
            .Replace("""Label("lines", 4, -12)""", """Label("_items", 4, -12)""", StringComparison.Ordinal)
            .Replace("List<Line> _lines", "List<Line> _items", StringComparison.Ordinal);

        Assert.Equal(expected, Apply(Text, new RenameMemberEdit("S.Order::_lines", "_items")));
    }

    [Fact]
    public void RenameLeavesAFormat02LabelAlone()
    {
        const string text = "using Csd;\nnamespace S;\npublic class A { [Label(4, -12)] public B Peer; }\npublic class B { }\n";

        Assert.Equal(text.Replace("B Peer", "B Other", StringComparison.Ordinal), Apply(text, new RenameMemberEdit("S.A::Peer", "Other")));
    }

    [Theory]
    [InlineData("S.Order::Buyer", "Customer", "public Customer? Customer { get; set; }")]
    [InlineData("S.Order::Changed", "Updated", "public event EventHandler? Updated;")]
    public void RenameWorksForPropertiesAndEvents(string member, string name, string line)
    {
        Assert.Contains(line, Apply(Text, new RenameMemberEdit(member, name)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("S.Order::_lines", "Count")]
    [InlineData("S.Order::_lines", "Nested")]
    [InlineData("S.Order::_lines", "Order")]
    [InlineData("S.Box`1::_x", "T")]
    [InlineData("S.Order::_lines", "class")]
    [InlineData("S.Order::_lines", "1st")]
    [InlineData("S.Order::Submit()", "Send")]
    [InlineData("S.Point::X", "Y")]
    public void InvalidRenamesAreRejected(string member, string name)
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new RenameMemberEdit(member, name)).Code);
    }

    [Fact]
    public void TheResultListsTheMemberItsEdgeAndItsNotes()
    {
        var outcome = EditApplier.Apply(Text, new RenameMemberEdit("S.Order::_lines", "_items"), Settings, TextMetrics.Default);

        Assert.Equal(
            [
                new RenamedId("S.Order::_lines", "S.Order::_items"),
                new RenamedId("composition:S.Order::_lines", "composition:S.Order::_items"),
                new RenamedId("note:S.Order::_lines#0", "note:S.Order::_items#0"),
            ],
            outcome.Renamed);
    }

    [Fact]
    public void OtherEditsReportNoRenames()
    {
        Assert.Null(EditApplier.Apply(Text, new SetMultiplicityEdit("S.Order::Buyer", Multiplicity.One), Settings, TextMetrics.Default).Renamed);
    }

    [Theory]
    [InlineData("S.Order::Buyer", Multiplicity.One, "public Customer Buyer")]
    [InlineData("S.Order::Buyer", Multiplicity.Many, "public List<Customer> Buyer")]
    [InlineData("S.Order::Extra", Multiplicity.ZeroOrOne, "public Line? Extra")]
    [InlineData("S.Order::Extra", Multiplicity.Many, "public Line[] Extra")]
    [InlineData("S.Order::Count", Multiplicity.ZeroOrOne, "public int? Count")]
    [InlineData("S.Order::Grid", Multiplicity.One, "public Line Grid")]
    [InlineData("S.Order::Maybe", Multiplicity.One, "public int Maybe")]
    [InlineData("S.Order::Qualified", Multiplicity.One, "public Line Qualified")]
    [InlineData("S.Order::Qualified", Multiplicity.Many, "public System.Collections.Generic.List<Line> Qualified")]
    public void MultiplicityRewritesTheType(string member, Multiplicity multiplicity, string expected)
    {
        Assert.Contains(expected, Apply(Text, new SetMultiplicityEdit(member, multiplicity)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Dictionary<string, Line>", Multiplicity.Many, "Dictionary<string, List<Line>>")]
    [InlineData("Dictionary<string, Line?>", Multiplicity.Many, "Dictionary<string, List<Line>>")]
    [InlineData("Dictionary<string, List<Line>>", Multiplicity.ZeroOrOne, "Dictionary<string, Line>")]
    [InlineData("Dictionary<string, Line>", Multiplicity.ZeroOrOne, "Dictionary<string, Line>")]
    [InlineData("IReadOnlyDictionary<string, Line[]>?", Multiplicity.ZeroOrOne, "IReadOnlyDictionary<string, Line>?")]
    [InlineData("SortedList<int, HashSet<Line>>", Multiplicity.Many, "SortedList<int, HashSet<Line>>")]
    [InlineData("Dictionary<int, List<IEnumerable<Line?>>>", Multiplicity.ZeroOrOne, "Dictionary<int, Line>")]
    [InlineData("Dictionary<(string idA, int idB), Line>", Multiplicity.Many, "Dictionary<(string idA, int idB), List<Line>>")]
    [InlineData("System.Collections.Generic.Dictionary<string, Line>", Multiplicity.Many, "System.Collections.Generic.Dictionary<string, List<Line>>")]
    [InlineData("Dictionary<string, Line?>", Multiplicity.ZeroOrOne, "Dictionary<string, Line>")]
    [InlineData("ILookup<string, Line>", Multiplicity.Many, "ILookup<string, Line>")]
    [InlineData("ILookup<string, Line>", Multiplicity.ZeroOrOne, "Dictionary<string, Line>")]
    [InlineData("ILookup<string, List<Line>>?", Multiplicity.ZeroOrOne, "Dictionary<string, Line>?")]
    [InlineData("System.Linq.ILookup<string, Line>", Multiplicity.ZeroOrOne, "global::System.Collections.Generic.Dictionary<string, Line>")]
    public void OfADictionaryOnlyTheValueTypeChanges(string type, Multiplicity multiplicity, string expected)
    {
        string With(string t) => $"using Csd;\nnamespace S;\npublic class Order\n{{\n    [Composition, Qualifier(\"code\"), From(Side.Top)]\n    public {t} ByCode {{ get; }} = []; // kept\n}}\npublic class Line {{ }}\n".Replace("Qualifier(\"code\"), ", t.Contains('(', StringComparison.Ordinal) ? "" : "Qualifier(\"code\"), ", StringComparison.Ordinal);

        Assert.Equal(With(expected), Apply(With(type), new SetMultiplicityEdit("S.Order::ByCode", multiplicity)));
    }

    [Theory]
    [InlineData("Dictionary<string, Line>", Multiplicity.One, "A key may have no value")]
    [InlineData("Dictionary<string, Dictionary<int, Line>>", Multiplicity.ZeroOrOne, "dictionaries themselves")]
    [InlineData("Dictionary<string, Dictionary<int, Line>?>", Multiplicity.ZeroOrOne, "dictionaries themselves")]
    [InlineData("Dictionary<string, List<Dictionary<int, Line>?>>", Multiplicity.ZeroOrOne, "dictionaries themselves")]
    public void MultiplicitiesADictionaryCannotHaveAreRejected(string type, Multiplicity multiplicity, string message)
    {
        var error = Fail($"using Csd;\nnamespace S;\npublic class Order {{ public {type} ByCode; }}\npublic class Line {{ }}\n", new SetMultiplicityEdit("S.Order::ByCode", multiplicity));

        Assert.Equal(ErrorCodes.InvalidEdit, error.Code);
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MultiplicityDropsTheKindAttributesArguments()
    {
        var expected = Text
            .Replace("""[Composition("1..*", "1"), Label""", "[Composition, Label", StringComparison.Ordinal)
            .Replace("List<Line> _lines", "Line _lines", StringComparison.Ordinal);

        Assert.Equal(expected, Apply(Text, new SetMultiplicityEdit("S.Order::_lines", Multiplicity.One)));
    }

    [Fact]
    public void AnAssociationThatOnlyGaveTheMultiplicityIsRemoved()
    {
        const string text = "using Csd;\n[diagram: Version(\"0.1\")]\nnamespace S;\npublic class A { [Association(\"0..1\")] public B? Peer; }\npublic class B { }\n";

        Assert.Equal("using Csd;\n[diagram: Version(\"0.1\")]\nnamespace S;\npublic class A { public B Peer; }\npublic class B { }\n", Apply(text, new SetMultiplicityEdit("S.A::Peer", Multiplicity.One)));
    }

    [Theory]
    [InlineData("S.Order::Submit()")]
    [InlineData("S.Order::Changed")]
    public void InvalidMultiplicityTargetsAreRejected(string member)
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new SetMultiplicityEdit(member, Multiplicity.Many)).Code);
    }
}

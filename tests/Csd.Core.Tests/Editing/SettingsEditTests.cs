using Csd.Core.Contracts;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary>File settings edits (diagram-contract 5.2, T-0070).</summary>
public class SettingsEditTests
{
    private const string TwoLists = """
        using Csd;

        [diagram: Version("0.1")]   // first
        [diagram: Title("Old"), Note("n", 1, 2)]

        namespace S;
        public class T { }
        """;

    [Fact]
    public void TitleMovesToTheFirstListAndLeavesTheOthers()
    {
        var expected = TwoLists
            .Replace("""Version("0.1")]""", """Version("0.1"), Title("New \"one\"")]""", StringComparison.Ordinal)
            .Replace("""Title("Old"), """, "", StringComparison.Ordinal);

        Assert.Equal(expected, Apply(TwoLists, new SetTitleEdit("New \"one\"")));
    }

    [Fact]
    public void TitleInTheFirstListIsReplacedInPlaceAndLaterOnesRemoved()
    {
        const string text = """
            using Csd;

            [diagram: Title("A"), Version("0.1")]
            [diagram: Title("B")]
            namespace S;
            """;

        Assert.Equal("""
            using Csd;

            [diagram: Title("C"), Version("0.1")]
            namespace S;
            """, Apply(text, new SetTitleEdit("C")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void AbsentOrEmptyTitleRemovesEveryTitle(string? title)
    {
        Assert.Equal(TwoLists.Replace("""Title("Old"), """, "", StringComparison.Ordinal), Apply(TwoLists, new SetTitleEdit(title)));
    }

    [Fact]
    public void AFileWithoutListsGetsOneAfterTheUsings()
    {
        const string text = "using Csd;\nnamespace S;\n";

        Assert.Equal("using Csd;\n\n[diagram: MemberStyle(MemberStyleKind.CSharp)]\nnamespace S;\n", Apply(text, new SetMemberStyleEdit(MemberStyle.CSharp)));
    }

    [Fact]
    public void UmlMemberStyleRemovesTheAttribute()
    {
        const string text = "using Csd;\n[diagram: Version(\"0.1\"), MemberStyle(MemberStyleKind.CSharp)]\nnamespace S;\n";

        Assert.Equal("using Csd;\n[diagram: Version(\"0.1\")]\nnamespace S;\n", Apply(text, new SetMemberStyleEdit(MemberStyle.Uml)));
    }

    [Fact]
    public void DependenciesWriteOneShowAndRemoveFileLevelHides()
    {
        const string text = """
            using Csd;
            [diagram: ShowDependencies(DependencySource.EventType), HideDependencies(DependencySource.Parameter)]
            namespace S;
            [HideDependencies]
            public class T { }
            """;

        Assert.Equal("""
            using Csd;
            [diagram: ShowDependencies(DependencySource.Parameter | DependencySource.ReturnType)]
            namespace S;
            [HideDependencies]
            public class T { }
            """, Apply(text, new SetDependenciesEdit([DependencySourceKind.ReturnType, DependencySourceKind.Parameter])));
    }

    [Fact]
    public void AllSixSourcesWriteShowDependenciesAlone()
    {
        const string text = "using Csd;\n[diagram: ShowDependencies(DependencySource.EventType)]\nnamespace S;\n";

        Assert.Equal("using Csd;\n[diagram: ShowDependencies]\nnamespace S;\n", Apply(text, new SetDependenciesEdit(Enum.GetValues<DependencySourceKind>())));
    }

    [Fact]
    public void NoSourcesRemoveBothFileLevelAttributes()
    {
        const string text = "using Csd;\n[diagram: Version(\"0.1\"), ShowDependencies, HideDependencies(DependencySource.Parameter)]\nnamespace S;\n";

        Assert.Equal("using Csd;\n[diagram: Version(\"0.1\")]\nnamespace S;\n", Apply(text, new SetDependenciesEdit([])));
    }

    [Fact]
    public void ScopeWritesOneIncludeAndOneExcludeInOrder()
    {
        const string text = """
            using Csd;
            [diagram: Include("A.*")]
            [diagram: Include("B.*"), Exclude("A.X")]
            namespace S;
            """;

        Assert.Equal("""
            using Csd;
            [diagram: Include("B.*", "A.*")]
            namespace S;
            """, Apply(text, new SetScopeEdit(["B.*", "A.*"], [])));
    }

    [Fact]
    public void AModelTypeNamedTitleGetsTheQualifiedAttribute()
    {
        const string text = """
            using Csd;
            namespace S;
            public class Title { }
            """;

        Assert.Equal("""
            using Csd;

            [diagram: Csd.Title("T")]
            namespace S;
            public class Title { }
            """, Apply(text, new SetTitleEdit("T")));
    }

    [Fact]
    public void UsingCsdIsAddedWhenMissing()
    {
        const string text = """
            using System;
            namespace S;
            """;

        Assert.Equal("""
            using Csd;
            using System;

            [diagram: Title("T")]
            namespace S;
            """, Apply(text, new SetTitleEdit("T")));
    }

    [Fact]
    public void AListOfOnlyTheMovedAttributeGoesButItsCommentStays()
    {
        const string text = """
            using Csd;
            [diagram: Version("0.1")]
            [diagram: Title("x")] // c
            namespace S;
            """;

        Assert.Equal("""
            using Csd;
            [diagram: Version("0.1"), Title("y")]
            // c
            namespace S;
            """, Apply(text, new SetTitleEdit("y")));
    }

    [Fact]
    public void EmptyScopePatternsAreRejected()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail("using Csd;\nnamespace S;\n", new SetScopeEdit([" "], [])).Code);
    }

    [Fact]
    public void TheModelReportsTheFileSettings()
    {
        const string text = """
            using Csd;
            [diagram: MemberStyle(MemberStyleKind.CSharp), ShowDependencies, HideDependencies(DependencySource.EventType), Include("S.*")]
            namespace S;
            public class T { public void M([ShowDependencies] T t) { } }
            """;

        var settings = Csd.Core.Diagram.DiagramBuilder.Build(Csd.Core.Model.CsdParser.Parse(text), TextMetrics.Default).Model!.Settings;

        Assert.Equal(MemberStyle.CSharp, settings.MemberStyle);
        Assert.Equal(
            [DependencySourceKind.Parameter, DependencySourceKind.ReturnType, DependencySourceKind.ConstructorParameter, DependencySourceKind.GenericConstraint, DependencySourceKind.BaseTypeArgument],
            settings.Dependencies);
        Assert.True(settings.ScopedDependencies);
        Assert.Equal(["S.*"], settings.Include);
        Assert.Empty(settings.Exclude);
    }
}

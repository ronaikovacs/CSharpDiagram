using Csd.Core.Contracts;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>setAccess</c> (diagram-contract 5.2, T-0072).</summary>
public class AccessEditTests
{
    private const string Text = """
        using Csd;
        namespace S;

        /// <summary>Doc.</summary>
        [Position(1, 2)]
        public abstract partial class T
        {
            static protected internal readonly int a = 1;
            int b;
            [Composition] private List<T> c = [];
            void M() { }
            public class Inner { }
        }

        partial class T { }

        interface I { void N(); }
        struct V { public int x; }
        """;

    [Fact]
    public void ReplacesTheAccessAndKeepsOtherModifiersInPlace()
    {
        Assert.Equal(Text.Replace("static protected internal readonly", "static private readonly", StringComparison.Ordinal), Apply(Text, new SetAccessEdit("S.T::a", Access.Private)));
    }

    [Fact]
    public void AddsTheAccessFirstWhenNoneIsWritten()
    {
        Assert.Equal(Text.Replace("    int b;", "    protected int b;", StringComparison.Ordinal), Apply(Text, new SetAccessEdit("S.T::b", Access.Protected)));
        Assert.Equal(Text.Replace("    void M()", "    internal void M()", StringComparison.Ordinal), Apply(Text, new SetAccessEdit("S.T::M()", Access.Internal)));
    }

    [Fact]
    public void WorksForMembersDrawnAsLines()
    {
        Assert.Equal(Text.Replace("[Composition] private List<T> c", "[Composition] public List<T> c", StringComparison.Ordinal), Apply(Text, new SetAccessEdit("S.T::c", Access.Public)));
    }

    [Fact]
    public void ChangesEveryPartOfAPartialType()
    {
        var expected = Text
            .Replace("public abstract partial class T", "internal abstract partial class T", StringComparison.Ordinal)
            .Replace("\npartial class T { }", "\ninternal partial class T { }", StringComparison.Ordinal);

        Assert.Equal(expected, Apply(Text, new SetAccessEdit("S.T", Access.Internal)));
    }

    [Fact]
    public void NestedTypesMayBePrivate()
    {
        Assert.Equal(Text.Replace("public class Inner", "private class Inner", StringComparison.Ordinal), Apply(Text, new SetAccessEdit("S.T.Inner", Access.Private)));
    }

    [Theory]
    [InlineData("S.T", Access.Private)]
    [InlineData("S.T", Access.ProtectedInternal)]
    [InlineData("S.I::N()", Access.Public)]
    [InlineData("S.V::x", Access.Protected)]
    [InlineData("S.T::nope", Access.Public)]
    public void InvalidTargetsAreRejected(string element, Access access)
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new SetAccessEdit(element, access)).Code);
    }

    [Theory]
    [InlineData("abstract class C { public abstract void M(); }", "S.C::M()", Access.Private)]
    [InlineData("class C { public virtual void M() { } }", "S.C::M()", Access.Private)]
    [InlineData("class B { public virtual void M() { } } class C : B { public override void M() { } }", "S.C::M()", Access.Internal)]
    [InlineData("class C { public int X { get; protected set; } }", "S.C::X", Access.Protected)]
    [InlineData("class C { public int X { get; private set; } }", "S.C::X", Access.Private)]
    [InlineData("partial class C { public partial void M(); public partial void M() { } }", "S.C::M()", Access.Internal)]
    public void AccessCSharpRejectsIsRejected(string types, string element, Access access)
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail($"namespace S;\n{types}\n", new SetAccessEdit(element, access)).Code);
    }

    [Fact]
    public void APropertyStaysWiderThanAPrivateAccessor()
    {
        const string text = "namespace S;\nabstract class C { public abstract int X { get; private set; } }\n";

        Assert.Equal(text.Replace("public abstract", "protected abstract", StringComparison.Ordinal), Apply(text, new SetAccessEdit("S.C::X", Access.Protected)));
    }

    [Fact]
    public void ExplicitInterfaceImplementationsAreRejected()
    {
        const string text = "namespace S;\ninterface I { void N(); }\nclass C : I { void I.N() { } }\n";

        Assert.Equal(ErrorCodes.InvalidEdit, Fail(text, new SetAccessEdit("S.C::I.N()", Access.Public)).Code);
    }
}

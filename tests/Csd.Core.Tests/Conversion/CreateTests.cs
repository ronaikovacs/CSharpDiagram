using Csd.Core.Contracts;
using Csd.Core.Conversion;
using Csd.Core.Model;

namespace Csd.Core.Tests.Conversion;

/// <summary><c>CsdGenerator.Create</c> (csd-syntax 6.1, T-0050).</summary>
public class CreateTests
{
    private static readonly string ExampleCode = Path.Combine(Fixtures.RepositoryRoot, "examples", "AbstractFactory", "AbstractFactory.cs");
    private static readonly string ExampleCsd = Path.Combine(Fixtures.RepositoryRoot, "examples", "AbstractFactory", "AbstractFactory.csd");
    private static readonly string Golden = Fixtures.PathOf(Path.Combine("conversion", "AbstractFactory.created.csd"));

    internal static string Create(params string[] sources) =>
        CsdGenerator.Create([.. sources.Select((s, i) => new SourceFile($"F{i}.cs", s))]).Text;

    private static string Body(string text) => text[(text.IndexOf("]\n", StringComparison.Ordinal) + 2)..];

    [Fact]
    public void AbstractFactoryMatchesTheGoldenFile()
    {
        var created = CsdGenerator.Create([new SourceFile("AbstractFactory.cs", File.ReadAllText(ExampleCode))]);
        if (Environment.GetEnvironmentVariable("CSD_UPDATE_GOLDEN") == "1")
        {
            File.WriteAllText(Golden, created.Text);
        }

        Assert.Empty(created.Diagnostics);
        Assert.Equal(File.ReadAllText(Golden).ReplaceLineEndings("\n"), created.Text);
    }

    [Fact]
    public void AbstractFactoryHasTheExamplesTypesMembersAndDocs()
    {
        var created = CsdParser.Parse(CsdGenerator.Create([new SourceFile("AbstractFactory.cs", File.ReadAllText(ExampleCode))]).Text);
        var example = CsdParser.Parse(File.ReadAllText(ExampleCsd));

        Assert.Empty(created.Diagnostics);
        Assert.Equal(["Examples.AbstractFactory.*"], created.File.Include);
        Assert.Equal(FormatVersion.Current, created.File.Version);
        Assert.Equal(example.Types.Select(t => t.Id), created.Types.Select(t => t.Id));
        foreach (var type in example.Types)
        {
            var other = created.FindType(type.Id)!;
            Assert.Equal(type.Doc, other.Doc);
            Assert.Equal(type.Members.Select(m => (m.Id, m.Visibility, m.IsStatic, m.Doc)), other.Members.Select(m => (m.Id, m.Visibility, m.IsStatic, m.Doc)));
        }
    }

    [Fact]
    public void WritesUsingsVersionIncludeAndAFileScopedNamespace()
    {
        var text = Create("using System.Text;\nusing System;\nusing Zeta;\nusing static System.Math;\nnamespace A.B { public class C { } }");

        Assert.Equal(
            "using Csd;\nusing System;\nusing System.Text;\nusing Zeta;\nusing static System.Math;\n\n" +
            "[diagram: Version(\"0.2\"), Include(\"A.B.*\")]\n\nnamespace A.B;\n\npublic class C\n{\n}\n",
            text);
    }

    [Fact]
    public void SeveralNamespacesAndGlobalTypesUseBlocks()
    {
        var text = Create("class G { }\nnamespace A { class X { } }", "namespace B { class Y { } }");

        Assert.Equal(
            "using Csd;\n\n[diagram: Version(\"0.2\"), Include(\"G\", \"A.*\", \"B.*\")]\n\nclass G\n{\n}\n\n" +
            "namespace A\n{\n    class X\n    {\n    }\n}\n\nnamespace B\n{\n    class Y\n    {\n    }\n}\n",
            text);
        Assert.Empty(CsdParser.Parse(text).Diagnostics);
    }

    [Fact]
    public void RemovesBodiesInitializersAndRealAttributes()
    {
        var text = Create("""
            namespace N;
            [Serializable]
            public class C
            {
                [Obsolete] private int _a = 1, _b;
                public const int Max = 10;
                public string Name { get; private set; } = "";
                public int Count => _a;
                public int Other { get { return 1; } set { _a = value; } }
                public event EventHandler Changed = delegate { };
                public event EventHandler Custom { add { } remove { } }
                public C([NotNull] string name) : this() { Name = name; } // comment
                public async Task RunAsync(int x = 3) { await Task.Delay(x); }
                public static C operator +(C a, C b) => a;
                public static implicit operator int(C c) => c._a;
                public int this[int i] => i;
                event EventHandler IFoo.Changed { add { } remove { } }
                static C() { }
                ~C() { }
                #region Hidden
                extern void Native();
                #endregion
            }
            """);

        Assert.Equal(
            """
            public class C
            {
                private int _a;
                private int _b;
                public const int Max = 10;

                public string Name { get; private set; }
                public int Count { get; }
                public int Other { get; set; }
                public event EventHandler Changed;
                public event EventHandler Custom;

                public C(string name);
                public Task RunAsync(int x = 3);
                public static C operator +(C a, C b);
                public static implicit operator int (C c);

                public int this[int i] { get; }
                event EventHandler IFoo.Changed { add; remove; }

                void Native();
            }

            """,
            Body(text)[15..]);
        Assert.Empty(CsdParser.Parse(text).Diagnostics);
    }

    [Fact]
    public void IncludeLeavesOutNamespacesAlreadyCovered()
    {
        Assert.Contains("Include(\"N.*\")]", Create("namespace N { class A { } namespace M { class B { } } }"), StringComparison.Ordinal);
    }

    [Fact]
    public void ExpandsRecordsAndPrimaryConstructors()
    {
        var text = Body(Create("""
            namespace N;
            public record Line(Product Product, int Quantity) : Base(Product) { public int Quantity { get; init; } = 1; }
            public record struct P(int X);
            public readonly record struct Q(int X);
            public class S(ILogger logger) { }
            """));

        Assert.Contains("public record Line : Base\n{\n    public Product Product { get; init; }\n\n    public Line(Product Product, int Quantity);\n\n    public int Quantity { get; init; }\n}\n", text, StringComparison.Ordinal);
        Assert.Contains("public record struct P\n{\n    public int X { get; set; }\n\n    public P(int X);\n}\n", text, StringComparison.Ordinal);
        Assert.Contains("public readonly record struct Q\n{\n    public int X { get; init; }\n\n    public Q(int X);\n}\n", text, StringComparison.Ordinal);
        Assert.Contains("public class S\n{\n    public S(ILogger logger);\n}\n", text, StringComparison.Ordinal);
    }

    [Fact]
    public void MergesPartialsAcrossFilesAndKeepsNestedTypes()
    {
        var created = CsdGenerator.Create(
        [
            new SourceFile("b.cs", "namespace N; partial class C : IB { public void B() { } partial void P(); public enum Kind { A = 1, B } }"),
            new SourceFile("a.cs", "namespace N; /// <summary>C.</summary>\npublic partial class C : IA { public void A() { } partial void P() { } }"),
        ]);
        var model = CsdParser.Parse(created.Text);

        Assert.Empty(model.Diagnostics);
        Assert.Equal(["N.C", "N.C.Kind"], model.Types.Select(t => t.Id));
        var c = model.FindType("N.C")!;
        Assert.Equal("C.", c.Doc);
        Assert.False(c.IsPartial);
        Assert.Equal(["N.C::A()", "N.C::P()", "N.C::B()"], c.Members.Select(m => m.Id));
        Assert.Contains("public class C : IA, IB\n", created.Text, StringComparison.Ordinal);
        Assert.Contains("    public enum Kind\n    {\n        A = 1,\n        B\n    }\n", created.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void KeepsDelegatesInterfacesGenericsAndDocs()
    {
        var text = Create("""
            namespace N;
            /// <summary>Handler.</summary>
            public delegate void Handler<T>(T item) where T : class;
            public interface IRepo<T> where T : class, new()
            {
                /// <summary>Gets one.</summary>
                /// <param name="id">The id.</param>
                T Get(int id);
                void Log() => Console.WriteLine();
                private void Helper() { }
                protected static int Count() => 0;
            }
            """);
        var model = CsdParser.Parse(text);

        Assert.Empty(model.Diagnostics);
        Assert.Contains("/// <summary>Handler.</summary>\npublic delegate void Handler<T>(T item)\n    where T : class;\n", text, StringComparison.Ordinal);
        Assert.Contains("public interface IRepo<T> where T : class, new()\n{\n    /// <summary>Gets one.</summary>\n    /// <param name=\"id\">The id.</param>\n    T Get(int id);\n    void Log();\n}\n", text, StringComparison.Ordinal);
        Assert.Equal(["N.Handler`1", "N.IRepo`1"], model.Types.Select(t => t.Id));
    }

    [Fact]
    public void WritesOneDeclarationPerVariable()
    {
        var text = Create("""
            namespace N;
            public class C
            {
                /// <summary>Ends.</summary>
                public int A = 1, B;
                public event EventHandler Opened, Closed;
            }
            """);

        Assert.Contains("    /// <summary>Ends.</summary>\n    public int A;\n\n    /// <summary>Ends.</summary>\n    public int B;\n", text, StringComparison.Ordinal);
        Assert.Contains("    public event EventHandler Opened;\n    public event EventHandler Closed;\n", text, StringComparison.Ordinal);
        Assert.Empty(CsdParser.Parse(text).Diagnostics);
    }

    [Fact]
    public void ReportsSyntaxErrorsDuplicatesAndNoTypes()
    {
        var created = CsdGenerator.Create(
        [
            new SourceFile("a.cs", "namespace N; class A { void M( }"),
            new SourceFile("b.cs", "namespace N; class A { }"),
        ]);
        var empty = CsdGenerator.Create([new SourceFile("c.cs", "// nothing")]);

        Assert.Equal(["CSD0200", "CSD0201"], created.Diagnostics.Select(d => d.Code));
        Assert.Contains("a.cs", created.Diagnostics[0].Message, StringComparison.Ordinal);
        Assert.Equal(["N.A"], CsdParser.Parse(created.Text).Types.Select(t => t.Id));
        Assert.Equal("CSD0202", Assert.Single(empty.Diagnostics).Code);
        Assert.Equal(DiagnosticSeverity.Info, empty.Diagnostics[0].Severity);
    }
}

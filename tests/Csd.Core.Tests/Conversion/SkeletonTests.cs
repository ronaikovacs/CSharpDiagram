using Csd.Core.Contracts;
using Csd.Core.Conversion;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Csd.Core.Tests.Conversion;

/// <summary><c>.csd</c> → C# skeleton (csd-syntax 6.3, T-0116, D-199, D-200).</summary>
public class SkeletonTests
{
    private static IReadOnlyList<GeneratedFile> Files(string text)
    {
        var result = SkeletonGenerator.Generate(text);
        Assert.Empty(result.Diagnostics);
        return result.Files;
    }

    private static string FileAt(IReadOnlyList<GeneratedFile> files, string path) => Assert.Single(files, f => f.Path == path).Text;

    /// <summary>Compiles the files against the runtime's assemblies; returns the errors.</summary>
    private static List<string> Errors(IReadOnlyList<GeneratedFile> files)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p));
        var compilation = CSharpCompilation.Create(
            "Skeleton",
            files.Select(f => CSharpSyntaxTree.ParseText(f.Text, new CSharpParseOptions(LanguageVersion.Preview), f.Path)),
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        return [.. compilation.GetDiagnostics().Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).Select(d => d.ToString())];
    }

    [Theory]
    [InlineData("AbstractFactory")]
    [InlineData("UmlDiagrams")]
    [InlineData("ProductCatalog")]
    public void TheExamplesCompile(string name)
    {
        var files = Files(File.ReadAllText(Path.Combine(Fixtures.RepositoryRoot, "examples", name, name + ".csd")));

        Assert.NotEmpty(files);
        Assert.Empty(Errors(files));
        Assert.All(files, f => Assert.DoesNotContain("Position(", f.Text, StringComparison.Ordinal));
        Assert.All(files, f => Assert.DoesNotContain("using Csd;", f.Text, StringComparison.Ordinal));
    }

    [Fact]
    public void AbstractFactoryFilesAndBodies()
    {
        var files = Files(File.ReadAllText(Path.Combine(Fixtures.RepositoryRoot, "examples", "AbstractFactory", "AbstractFactory.csd")));
        var configurator = FileAt(files, "Examples/AbstractFactory/ApplicationConfigurator.cs");

        Assert.StartsWith("using System;\n", configurator, StringComparison.Ordinal);
        Assert.Contains("namespace Examples.AbstractFactory;\n", configurator, StringComparison.Ordinal);
        Assert.Contains("public Application Main()\n    {\n        throw new NotImplementedException();\n    }", configurator, StringComparison.Ordinal);
        Assert.Contains("/// <summary>Application settings read at startup.</summary>\npublic record AppConfig(string OS);", FileAt(files, "Examples/AbstractFactory/AppConfig.cs"), StringComparison.Ordinal);
        Assert.Contains("void Paint();", FileAt(files, "Examples/AbstractFactory/IButton.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheQualifierAttributeIsRemovedAndTupleNamesStay()
    {
        var files = Files("""
            using Csd;
            using System.Collections.Generic;
            public class Shop { [Qualifier("sku")] public Dictionary<string, Product> BySku { get; } public Dictionary<(string idA, int idB), Product> ById { get; } }
            public class Product { }
            """);

        Assert.DoesNotContain("Qualifier", FileAt(files, "Shop.cs"), StringComparison.Ordinal);
        Assert.Contains("Dictionary<(string idA, int idB), Product> ById", FileAt(files, "Shop.cs"), StringComparison.Ordinal);
        Assert.Empty(Errors(files));
    }

    [Fact]
    public void PathsNamespacesGenericsAndClashes()
    {
        const string text = """
            using Csd;
            using System.Collections.Generic;
            [diagram: Title("T")]
            namespace Shop
            {
                namespace Orders
                {
                    [Position(1, 2)]
                    public class Order { public class Line { } }
                    public class Order<T> { public List<T> Items { get; set; } }
                    public class Repo<T> where T : class { }
                    public delegate void Changed(Order o);
                }
            }
            public enum Global { A }
            """;
        var files = Files(text);

        Assert.Equal(["Shop/Orders/Order.cs", "Shop/Orders/Order{T}.cs", "Shop/Orders/Repo.cs", "Shop/Orders/Changed.cs", "Global.cs"], files.Select(f => f.Path));
        Assert.Contains("public class Line", FileAt(files, "Shop/Orders/Order.cs"), StringComparison.Ordinal);
        Assert.StartsWith("using System.Collections.Generic;\n\nnamespace Shop.Orders;\n", FileAt(files, "Shop/Orders/Order{T}.cs"), StringComparison.Ordinal);
        Assert.Equal("using System.Collections.Generic;\n\npublic enum Global\n{\n    A\n}\n", FileAt(files, "Global.cs"));
        Assert.Empty(Errors(files));
    }

    [Fact]
    public void BodiesWhereCSharpNeedsThem()
    {
        const string text = """
            using Csd;
            namespace S;
            public interface I { int M(); event System.EventHandler E; }
            public abstract class A : I
            {
                [Note("n", 0, 0)]
                public abstract void Run();
                public int M();
                public event System.EventHandler E;
                public int this[int i] { get; set; }
                public event System.EventHandler F { add; remove; }
                public static A operator +(A a, A b);
                public static implicit operator int(A a);
                public A();
                public int Done() => 42;
                public int Auto { get; set; }
                [Obsolete] public void Old();
                ~A();
            }
            public partial class P { partial void Hook(); }
            """;
        var files = Files(text);
        var a = FileAt(files, "S/A.cs");

        Assert.Empty(Errors(files));
        Assert.Contains("public abstract void Run();", a, StringComparison.Ordinal);
        Assert.Contains("get => throw new NotImplementedException();", a, StringComparison.Ordinal);
        Assert.Contains("add => throw new NotImplementedException();", a, StringComparison.Ordinal);
        Assert.Contains("public int Done() => 42;", a, StringComparison.Ordinal);
        Assert.Contains("public int Auto { get; set; }", a, StringComparison.Ordinal);
        Assert.Contains("[Obsolete]", a, StringComparison.Ordinal);
        Assert.DoesNotContain("Note(", a, StringComparison.Ordinal);
        Assert.Contains("int M();", FileAt(files, "S/I.cs"), StringComparison.Ordinal);
        Assert.Contains("partial void Hook();", FileAt(files, "S/P.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void ConstructorsCallABaseConstructorTheFileDeclares()
    {
        const string text = """
            using Csd;
            namespace S;
            public abstract class Base { protected Base(string name, int size); }
            public class Same : Base { public Same(string name); }
            public class Other : Base { public Other(); }
            """;
        var files = Files(text);

        Assert.Contains("public Same(string name) : base(name, default(int)!)", FileAt(files, "S/Same.cs"), StringComparison.Ordinal);
        Assert.Contains("public Other() : base(default(string)!, default(int)!)", FileAt(files, "S/Other.cs"), StringComparison.Ordinal);
        Assert.Empty(Errors(files));
    }

    [Fact]
    public void ReviewCasesCompile()
    {
        const string text = """
            global using System.Text;
            using Csd;
            using static Csd.Side;
            namespace Shop
            {
                using System.Collections.Generic;
                public class A { public A(int x); private A(string s); public List<int> L { get; } }
                public class B : A { }
                public abstract class C : A { }
                public record Shape { public Shape(string Name); public string Name { get; init; } }
                public record Circle : Shape { public Circle(string Name, double R); public double R { get; init; } }
                public record Pos(string Name);
                public record FromPos : Pos { }
                public interface I { static I Create(); int M(); }
                public partial class P { public partial int Count(); partial void Hook(); }
                public class order { }
                public class Order { public StringBuilder S { get; } }
            }
            """;
        var files = Files(text);

        Assert.Empty(Errors(files));
        Assert.StartsWith("global using System.Text;\n", files[0].Text, StringComparison.Ordinal);
        Assert.Single(files, f => f.Text.Contains("global using", StringComparison.Ordinal));
        Assert.Contains("namespace Shop;\n\nusing System.Collections.Generic;\n", FileAt(files, "Shop/A.cs"), StringComparison.Ordinal);
        Assert.DoesNotContain("Csd", string.Concat(files.Select(f => f.Text)), StringComparison.Ordinal);
        Assert.Contains("public B() : base(default(int)!)", FileAt(files, "Shop/B.cs"), StringComparison.Ordinal);
        Assert.Contains("protected C() : base(default(int)!)", FileAt(files, "Shop/C.cs"), StringComparison.Ordinal);
        Assert.Contains(": base(Name)", FileAt(files, "Shop/Circle.cs"), StringComparison.Ordinal);
        Assert.Contains("static I Create()\n    {", FileAt(files, "Shop/I.cs"), StringComparison.Ordinal);
        Assert.Contains("public int Count()\n", FileAt(files, "Shop/P.cs"), StringComparison.Ordinal);
        Assert.Contains(files, f => f.Path == "Shop/Order_2.cs");
    }

    [Fact]
    public void RecordsArePositionalOnlyWhenNothingIsLost()
    {
        const string text = """
            using Csd;
            namespace S;
            public record A { public A(int X, string Y); public int X { get; init; } public string Y { get; init; } }
            public record struct B { public B(int X); public int X { get; set; } }
            public readonly record struct C { public C(int X); public int X { get; init; } }
            public record D { public D(int X); public int X { get; init; } public void M(); }
            public record E { public E(int X); public int X { get; set; } }
            """;
        var files = Files(text);

        Assert.Contains("public record A(int X, string Y);", FileAt(files, "S/A.cs"), StringComparison.Ordinal);
        Assert.Contains("public record struct B(int X);", FileAt(files, "S/B.cs"), StringComparison.Ordinal);
        Assert.Contains("public readonly record struct C(int X);", FileAt(files, "S/C.cs"), StringComparison.Ordinal);
        Assert.Contains("public void M()", FileAt(files, "S/D.cs"), StringComparison.Ordinal);
        Assert.Contains("public int X { get; set; }", FileAt(files, "S/E.cs"), StringComparison.Ordinal);
        Assert.Empty(Errors(files));
    }

    [Fact]
    public void ATextWithErrorsGivesNoFiles()
    {
        var result = SkeletonGenerator.Generate("using Csd;\nnamespace S;\nclass T { private int _x, _y; }\n");

        Assert.Empty(result.Files);
        Assert.Contains(result.Diagnostics, d => d.Code == "CSD0015");
    }
}

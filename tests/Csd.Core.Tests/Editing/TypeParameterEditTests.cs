using Csd.Core.Contracts;
using Csd.Core.Editing;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>setTypeParameters</c> (diagram-contract 5.2, T-0165).</summary>
public class TypeParameterEditTests
{
    private const string Head = "using Csd;\n\nnamespace S;\n\n";

    /// <summary>The wanted type parameters: <c>T</c> kept, <c>T=K</c> renamed to K, <c>+U</c> added, each with <c>: constraints</c>.</summary>
    private static SetTypeParametersEdit Edit(string box, string wanted) => new(box, [.. wanted.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(w =>
    {
        var parts = w.Split(':', 2);
        var name = parts[0].Trim();
        var constraints = parts.Length > 1 ? parts[1].Trim() : null;
        return name[0] == '+' ? new TypeParameterChange(name[1..], null, constraints)
            : name.Contains('=', StringComparison.Ordinal) ? new TypeParameterChange(name.Split('=')[1], name.Split('=')[0], constraints)
            : new TypeParameterChange(name, name, constraints);
    })]);

    private static string Set(string body, string box, string wanted) => Apply(Head + body, Edit("S." + box, wanted))[Head.Length..];

    private static string Refused(string body, string box, string wanted)
    {
        var error = Fail(Head + body, Edit("S." + box, wanted));
        Assert.Equal(ErrorCodes.InvalidEdit, error.Code);
        return error.Message;
    }

    [Theory]
    [InlineData("T;+U", "class Repo<T, U> { }\nclass C : Repo<int, object> { Repo<Repo<int, object>, object>? X; S.Repo<string, object>[] Y; }\n")]
    [InlineData("T;+U;+V: class", "class Repo<T, U, V> where V : class { }\nclass C : Repo<int, object, object> { Repo<Repo<int, object, object>, object, object>? X; S.Repo<string, object, object>[] Y; }\n")]
    [InlineData("", "class Repo { }\nclass C : Repo { Repo? X; S.Repo[] Y; }\n")]
    [InlineData("+U", "class Repo<U> { }\nclass C : Repo<object> { Repo<object>? X; S.Repo<object>[] Y; }\n")]
    [InlineData("T=K", "class Repo<K> { }\nclass C : Repo<int> { Repo<Repo<int>>? X; S.Repo<string>[] Y; }\n")]
    [InlineData("T", "class Repo<T> { }\nclass C : Repo<int> { Repo<Repo<int>>? X; S.Repo<string>[] Y; }\n")]
    public void ReferencesFollow(string wanted, string expected)
    {
        Assert.Equal(expected, Set("class Repo<T> { }\nclass C : Repo<int> { Repo<Repo<int>>? X; S.Repo<string>[] Y; }\n", "Repo`1", wanted));
    }

    [Theory]
    [InlineData("A;B", "class M<A, B> { }\nclass X { M<int, M<int, bool>> F; }\n")]
    [InlineData("B;C", "class M<B, C> { }\nclass X { M<M<bool, char>, char> F; }\n")]
    [InlineData("A;C", "class M<A, C> { }\nclass X { M<int, char> F; }\n")]
    [InlineData("C", "class M<C> { }\nclass X { M<char> F; }\n")]
    [InlineData("B;+D", "class M<B, D> { }\nclass X { M<M<bool, object>, object> F; }\n")]
    [InlineData("A;B=Z;C;+D", "class M<A, Z, C, D> { }\nclass X { M<int, M<int, bool, char, object>, char, object> F; }\n")]
    public void ArgumentsOfRemovedParametersAreDropped(string wanted, string expected)
    {
        Assert.Equal(expected, Set("class M<A, B, C> { }\nclass X { M<int, M<int, bool, char>, char> F; }\n", "M`3", wanted));
    }

    [Fact]
    public void MakingATypeGenericPassesItsParameterOnInsideIt()
    {
        Assert.Equal(
            "class Node<T> : IComparable<Node<T>>\n{\n    public Node();\n    public Node<T>? Next;\n    static Node<T> Make() => new Node<T>();\n    class Item { Node<T> Owner; }\n}\nclass Tree { Node<object> Root; int C() => typeof(Node<object>).Name.Length; }\n",
            Set("class Node : IComparable<Node>\n{\n    public Node();\n    public Node? Next;\n    static Node Make() => new Node();\n    class Item { Node Owner; }\n}\nclass Tree { Node Root; int C() => typeof(Node).Name.Length; }\n", "Node", "+T"));
        Assert.Equal(
            "class Node<T, U> { Node<T, U> Next; Node<int, object> Other; void M<U>(Node<T, object> n); }\n",
            Set("class Node<T> { Node<T> Next; Node<int> Other; void M<U>(Node<T> n); }\n", "Node`1", "T;+U"));
    }

    [Fact]
    public void RenamingReachesEveryUseAndNothingElse()
    {
        Assert.Equal(
            """
            /// <summary>Holds <typeparamref name="TItem"/>.</summary>
            /// <typeparam name="TItem">The type; T stays in text.</typeparam>
            interface IRepo<out TItem> : IEnumerable<TItem> where TItem : IEntity<TItem>
            {
                TItem Get(int T);
                List<TItem[]> All { get; }
                void M<T>(T other);
                /// <typeparam name="T">Its own.</typeparam>
                T N<T>();
                class Item { TItem Value; int T; int V() => T + typeof(TItem).Name.Length; }
            }
            class C<T> { IRepo<T> R; }

            """.ReplaceLineEndings("\n"),
            Set("""
            /// <summary>Holds <typeparamref name="T"/>.</summary>
            /// <typeparam name="T">The type; T stays in text.</typeparam>
            interface IRepo<out T> : IEnumerable<T> where T : IEntity<T>
            {
                T Get(int T);
                List<T[]> All { get; }
                void M<T>(T other);
                /// <typeparam name="T">Its own.</typeparam>
                T N<T>();
                class Item { T Value; int T; int V() => T + typeof(T).Name.Length; }
            }
            class C<T> { IRepo<T> R; }

            """.ReplaceLineEndings("\n"), "IRepo`1", "T=TItem: IEntity<T>"));
    }

    [Fact]
    public void TwoNamesCanBeSwapped()
    {
        Assert.Equal("class M<B, A> { B X; A Y; }\n", Set("class M<A, B> { A X; B Y; }\n", "M`2", "A=B;B=A"));
    }

    [Theory]
    [InlineData("class A<T> { }", "T: class, IEntity, new()", "class A<T> where T : class, IEntity, new() { }")]
    [InlineData("class A<T> : B { }", "T:  struct ", "class A<T> : B where T : struct { }")]
    [InlineData("class A<T>(int x) { }", "T: notnull", "class A<T>(int x) where T : notnull { }")]
    [InlineData("class A<T> where T : class { }", "T", "class A<T> { }")]
    [InlineData("class A<T> where T : class { }", "T: class?", "class A<T> where T : class? { }")]
    [InlineData("class A<T, U> where T : class where U : T { }", "T: class;U", "class A<T, U> where T : class { }")]
    [InlineData("class A<T, U> where T : class { }", "T: class;U: IList<T>", "class A<T, U> where T : class where U : IList<T> { }")]
    [InlineData("class A<T, U> where U : class { }", "T", "class A<T> { }")]
    [InlineData("class A<T> where T : class { }", "+X: new()", "class A<X> where X : new() { }")]
    [InlineData("class A { }", "+X: new();+Y: X", "class A<X, Y> where X : new() where Y : X { }")]
    [InlineData("class A<T> where T : IComparable<T> { }", "T=U: IComparable<T>, new()", "class A<U> where U : IComparable<U>, new() { }")]
    [InlineData("class A<T> where T : IComparable<T> { }", "T=U: IComparable<U>, new()", "class A<U> where U : IComparable<U>, new() { }")]
    [InlineData("class A<T, U> where U : IList<T> { }", "T=K;U: class, IList<T>, N.T", "class A<K, U> where U : class, IList<K>, N.T { }")]
    [InlineData("class A<T, U> where U : IList<T> { }", "T=U;U=T: class, IList<U>", "class A<U, T> where T : class, IList<U> { }")]
    [InlineData("class A<T> { }", "T=K;+V: IList<T>", "class A<K, V> where V : IList<K> { }")]
    [InlineData("class A<T> where T : A<T> { }", "T: A<T>;+U", "class A<T, U> where T : A<T, U> { }")]
    [InlineData("class A<T> where T : A<T> { }", "T: A<T, U>, new();+U", "class A<T, U> where T : A<T, U>, new() { }")]
    [InlineData("class A<T> { }", "T: A, new()", "class A<T> where T : A, new() { }")]
    [InlineData("delegate T A<T>(T x);", "T=R: new()", "delegate R A<R>(R x) where R : new();")]
    [InlineData("class A<T> // keep\n    where T : class // this\n{\n}", "T", "class A<T> // keep\n     // this\n{\n}")]
    [InlineData("class A<T>\n    where T : class\n{\n}", "T: class;+U: struct", "class A<T, U>\n    where T : class\n    where U : struct\n{\n}")]
    [InlineData("class A<T> where T : IFoo,   new() { }", "T: IFoo, new()", "class A<T> where T : IFoo,   new() { }")]
    public void Constraints(string before, string wanted, string expected)
    {
        var arity = before[..before.IndexOfAny(['{', '('])].Contains("T, U", StringComparison.Ordinal) ? "`2" : before.Contains("A<T>", StringComparison.Ordinal) ? "`1" : "";
        Assert.Equal(expected + "\n", Set(before + "\n", "A" + arity, wanted));
    }

    [Fact]
    public void EveryPartialPartIsChanged()
    {
        Assert.Equal(
            "partial class A<X, U> where X : class { X F; }\npartial class A<X, U> { X G; }\npartial class A<X, U> where X : class { }\n",
            Set("partial class A<T> where T : new() { T F; }\npartial class A<T> { T G; }\npartial class A<T> where T : new() { }\n", "A`1", "T=X: class;+U"));
    }

    [Fact]
    public void AttributesStringsCrefsAndAliasesFollow()
    {
        const string text = """
            using Csd;
            using R = S.Repo<int>;

            namespace S;

            /// <summary>See <see cref="Repo{T}"/> and <see cref="Repo{T}.Add(T)"/>.</summary>
            [From<Repo<int>>(Side.Top), Draw("S.Repo<int>", "U20")]
            class C : Repo<int> { int A() => typeof(Repo<>).Name.Length + nameof(Repo<int>).Length; string S => "Repo<int>"; }

            class Repo<T> { public void Add(T item); }

            """;
        Assert.Equal(
            text.Replace("Repo<int>;", "Repo<int, object>;", StringComparison.Ordinal)
                .Replace("Repo{T}", "Repo{T, U}", StringComparison.Ordinal)
                .Replace("[From<Repo<int>>(Side.Top), Draw(\"S.Repo<int>\"", "[From<Repo<int, object>>(Side.Top), Draw(\"S.Repo<int, object>\"", StringComparison.Ordinal)
                .Replace(": Repo<int> {", ": Repo<int, object> {", StringComparison.Ordinal)
                .Replace("typeof(Repo<>)", "typeof(Repo<,>)", StringComparison.Ordinal)
                .Replace("nameof(Repo<int>)", "nameof(Repo<int, object>)", StringComparison.Ordinal)
                .Replace("class Repo<T>", "class Repo<T, U>", StringComparison.Ordinal),
            Apply(text, Edit("S.Repo`1", "T;+U")));
    }

    [Fact]
    public void NamesInCrefsKeepTheirMeaning()
    {
        const string body = "/// <see cref=\"Box{T}.Add(T)\"/> <see cref=\"Add(T)\"/> <see cref=\"All(List{T})\"/>\nclass Box<T> { void Add(T x); void All(List<T> x); }\n/// <see cref=\"Use(Box{int})\"/>\nclass C { void Use(Box<int> b); }\n";
        Assert.Equal(
            "/// <see cref=\"Box{T}.Add(T)\"/> <see cref=\"Add(U)\"/> <see cref=\"All(List{U})\"/>\nclass Box<U> { void Add(U x); void All(List<U> x); }\n/// <see cref=\"Use(Box{int})\"/>\nclass C { void Use(Box<int> b); }\n",
            Set(body, "Box`1", "T=U"));
        Assert.Contains("/// <see cref=\"Use(Box{int, object})\"/>", Set(body, "Box`1", "T;+U"), StringComparison.Ordinal);
        Assert.Contains("cref=\"Box{T, U}.Add(T)\"", Set(body, "Box`1", "T;+U"), StringComparison.Ordinal);
    }

    [Fact]
    public void ACrefThatNamesTheTypeTwiceStaysRight()
    {
        Assert.Equal(
            "class Box<T, U> { void Merge(Box<T, U> b); }\n/// <see cref=\"Box{X, U}.Merge(Box{X, U})\"/>\nclass C { }\n",
            Set("class Box<T> { void Merge(Box<T> b); }\n/// <see cref=\"Box{X}.Merge(Box{X})\"/>\nclass C { }\n", "Box`1", "T;+U"));
    }

    [Fact]
    public void AStringNameMayHaveASpaceBeforeItsArguments()
    {
        Assert.Equal(
            "[From(\"Repo <Order, object>\", Side.Top)]\nclass C : Repo<Order, object> { }\nclass Repo<T, U> { }\nclass Order { }\n",
            Set("[From(\"Repo <Order>\", Side.Top)]\nclass C : Repo<Order> { }\nclass Repo<T> { }\nclass Order { }\n", "Repo`1", "T;+U"));
    }

    [Fact]
    public void AMentionOfARemovedParameterBecomesText()
    {
        Assert.Equal("/// <summary>Of <c>T</c>.</summary>\nclass A { }\n", Set("/// <summary>Of <typeparamref name=\"T\"/>.</summary>\nclass A<T> { }\n", "A`1", ""));
    }

    [Fact]
    public void TheDocCommentOfARemovedParameterGoesWithIt()
    {
        Assert.Equal(
            "/// <summary>A.</summary>\n/// <typeparam name=\"T\">Kept.</typeparam>\nclass A<T> { }\n",
            Set("/// <summary>A.</summary>\n/// <typeparam name=\"T\">Kept.</typeparam>\n/// <typeparam name=\"U\">Gone,\n/// all of it.</typeparam>\nclass A<T, U> { }\n", "A`2", "T"));
    }

    [Theory]
    [InlineData("class A<T> { T Value; }", "A`1", "", "'T' is still used in 'Value'.")]
    [InlineData("class A<T> { void Add(List<T> x); }", "A`1", "+U", "'T' is still used in 'Add'.")]
    [InlineData("class A<T> : B<T> { }", "A`1", "", "'T' is still used in the base list.")]
    [InlineData("class A<T, U> where U : IList<T> { }", "A`2", "U: IList<T>", "'T' is still used in the constraints of 'U'.")]
    [InlineData("class A<T, U> { }", "A`2", "U: IList<T>", "'T' is still used in the constraints of 'U'.")]
    [InlineData("class A<T> { class N { T X; } }", "A`1", "", "'T' is still used in 'A' (line 5).")]
    [InlineData("class A<T> { }", "A`1", "T;+T", "Two type parameters are called 'T'.")]
    [InlineData("class A<T> { }", "A`1", "T;+A", "'A' is the name of 'A' or of one of its members or nested types.")]
    [InlineData("class A<T> { int X; }", "A`1", "T=X", "'X' is the name of 'A' or of one of its members or nested types.")]
    [InlineData("class A<T> { }", "A`1", "T=1x", "'1x' is not a valid type parameter name.")]
    [InlineData("class A<T> { }", "A`1", "T=class", "'class' is not a valid type parameter name.")]
    [InlineData("class A<T> { Order X; } class Order { }", "A`1", "T=Order", "'Order' already means something else in 'A'.")]
    [InlineData("class A<T> { Guid X; }", "A`1", "T;+Guid", "'Guid' already means something else in 'A'.")]
    [InlineData("class A<T> { void M<U>(T t, U u); }", "A`1", "T=U", "A method or nested type of 'A' that uses 'T' already has a type parameter 'U'.")]
    [InlineData("class A<T> { }", "A`1", "X", "'A' has no type parameter 'X'.")]
    [InlineData("class A<T, U> { }", "A`2", "U;T", "Existing type parameters keep their order; new ones go last.")]
    [InlineData("class A<T> { }", "A`1", "+U;T", "Existing type parameters keep their order; new ones go last.")]
    [InlineData("class A<T> { } class A { }", "A`1", "", "There is already a type 'A' with no type parameters.")]
    [InlineData("enum A { X }", "A", "+T", "An enum cannot have type parameters.")]
    [InlineData("class A<T> { }", "A`1", "T: new(), class", "'class' must be the first constraint of 'T'.")]
    [InlineData("class A<T> { }", "A`1", "T: new(), IFoo", "'new()' must be the last constraint of 'T'.")]
    [InlineData("class A<T> { }", "A`1", "T: struct, new()", "'struct' and 'new()' cannot be combined for 'T'.")]
    [InlineData("class A<T> { }", "A`1", "T: IFoo, IFoo", "'IFoo' is there twice for 'T'.")]
    [InlineData("class A<T> { }", "A`1", "T: IFoo {", "'IFoo {' are not valid constraints for 'T'.")]
    [InlineData("class A<T> { }", "A`1", "T: IFoo where T : IBar", "'IFoo where T : IBar' are not valid constraints for 'T'.")]
    [InlineData("class A<T> { }", "A`1", "T: IFoo // x", "'IFoo // x' are not valid constraints for 'T'.")]
    [InlineData("class A<T> where T : A<T> { }", "A`1", "T: A<T>, new();+U", "'A<T>' in the constraints of 'T' does not fit the new type parameters of 'A'.")]
    [InlineData("class A<T> where T : A<T> { }", "A`1", "T: S.A<T>, new();+U", "'A<T>' in the constraints of 'T' does not fit the new type parameters of 'A'.")]
    [InlineData("class A<T> { }", "Nope", "+T", "Unknown box 'S.Nope'.")]
    public void Refusals(string body, string box, string wanted, string message)
    {
        Assert.Equal(message, Refused(body + "\n", box, wanted));
    }

    [Fact]
    public void AParameterUsedOnlyWhereTheTypeNamesItselfCanBeRemoved()
    {
        Assert.Equal("class Node { Node Next; }\n", Set("class Node<T> where T : class { Node<T> Next; }\n", "Node`1", ""));
    }

    [Fact]
    public void RenamedListsEveryChangedIdAndNoLineDisappears()
    {
        const string text = Head + "[Note(\"n\", 10, 10)]\nclass Repo<T>\n{\n    public void Add(T item);\n    public Order Last;\n    class Item { }\n}\nclass Order { public void Use(Repo<int> r); public Repo<int> Home; }\nclass Orders : Repo<Order> { }\n";
        var outcome = EditApplier.Apply(text, Edit("S.Repo`1", "T=X;+U"), Settings, TextMetrics.Default);
        var renamed = outcome.Renamed!;

        Assert.Contains(new RenamedId("S.Repo`1", "S.Repo`2"), renamed);
        Assert.Contains(new RenamedId("S.Repo`1.Item", "S.Repo`2.Item"), renamed);
        Assert.Contains(new RenamedId("S.Repo`1::Add(T)", "S.Repo`2::Add(X)"), renamed);
        Assert.Contains(new RenamedId("association:S.Repo`1::Last", "association:S.Repo`2::Last"), renamed);
        Assert.Contains(new RenamedId("S.Order::Use(Repo<int>)", "S.Order::Use(Repo<int,object>)"), renamed);
        Assert.Contains(new RenamedId("generalization:S.Orders->Repo<Order>", "generalization:S.Orders->Repo<Order,object>"), renamed);
        Assert.Contains(new RenamedId("note:S.Repo`1#0", "note:S.Repo`2#0"), renamed);

        static int Lines(string t) => Csd.Core.Diagram.DiagramBuilder.Build(Csd.Core.Model.CsdParser.Parse(t), TextMetrics.Default).Model.Edges.Count;
        Assert.Equal(Lines(text), Lines(ApplyEdits(text, outcome.Edits)));
    }

    [Fact]
    public void ABatchWithARenameFollowsTheIds()
    {
        const string text = Head + "class A<T> { }\nclass C : A<int> { }\n";
        var batch = new BatchEdit([Edit("S.A`1", "T;+U"), new RenameTypeEdit("S.A`2", "B")]);

        Assert.Equal(Head + "class B<T, U> { }\nclass C : B<int, object> { }\n", Apply(text, batch));
        Assert.Contains(new RenamedId("S.A`1", "S.B`2"), EditApplier.Apply(text, batch, Settings, TextMetrics.Default).Renamed!);
    }
}

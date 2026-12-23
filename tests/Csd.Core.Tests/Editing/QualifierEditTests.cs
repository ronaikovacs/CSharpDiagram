using Csd.Core.Contracts;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>setQualifier</c> (diagram-contract 5.2, T-0162).</summary>
public class QualifierEditTests
{
    private const string Id = "S.Shop::Products";

    /// <summary>A shop with one member, written with everything the edit has to keep.</summary>
    private static string Shop(string type, string attribute = "") =>
        $"using Csd;\nnamespace S;\npublic class Shop\n{{\n    /// <summary>Kept.</summary>\n    [Composition{attribute}, From(Side.Top)]\n    public {type} Products {{ get; }} = []; // kept\n}}\npublic class Product {{ }}\n";

    private static IReadOnlyList<QualifierPart> Parts(string parts) =>
        [.. parts.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split(' ') is [var type, var name] ? new QualifierPart(type, name) : new QualifierPart(p))];

    [Theory]
    // Add
    [InlineData("List<Product>", "", "string sku", "Dictionary<string, Product>", ", Qualifier(\"sku\")")]
    [InlineData("Product", "", "string", "Dictionary<string, Product>", "")]
    [InlineData("Product?", "", "string", "Dictionary<string, Product>", "")]
    [InlineData("Product[]", "", "int", "Dictionary<int, Product>", "")]
    [InlineData("HashSet<Product>?", "", "int", "Dictionary<int, Product>?", "")]
    [InlineData("List<Product>", "", "string idA|int idB", "Dictionary<(string idA, int idB), Product>", "")]
    [InlineData("List<Product>", "", "string idA|int idB|Guid idC", "Dictionary<(string idA, int idB, Guid idC), Product>", "")]
    [InlineData("List<Product>", "", "string|int idB", "Dictionary<(string, int idB), Product>", "")]
    [InlineData("List<Product>", "", "string class|int Item2", "Dictionary<(string @class, int), Product>", "")]
    // Change
    [InlineData("Dictionary<string, Product>", ", Qualifier(\"sku\")", "string code", "Dictionary<string, Product>", ", Qualifier(\"code\")")]
    [InlineData("Dictionary<string, Product>", ", Qualifier(\"sku\")", "string", "Dictionary<string, Product>", "")]
    [InlineData("Dictionary<string, Product>", ", Qualifier(\"sku\")", "string sku|int page", "Dictionary<(string sku, int page), Product>", "")]
    [InlineData("Dictionary<(string idA, int idB), List<Product>>", "", "int idB", "Dictionary<int, List<Product>>", ", Qualifier(\"idB\")")]
    [InlineData("IReadOnlyDictionary<string, Product>?", "", "Guid", "IReadOnlyDictionary<Guid, Product>?", "")]
    [InlineData("ILookup<string, Product>", "", "int page", "ILookup<int, Product>", ", Qualifier(\"page\")")]
    // Remove
    [InlineData("Dictionary<string, Product>", ", Qualifier(\"sku\")", "", "List<Product>", "")]
    [InlineData("Dictionary<string, List<Product>>", "", "", "List<Product>", "")]
    [InlineData("Dictionary<(string idA, int idB), HashSet<Product>>?", "", "", "HashSet<Product>?", "")]
    [InlineData("SortedList<string, Product[]>", "", "", "Product[]", "")]
    [InlineData("ILookup<string, Product>", "", "", "List<Product>", "")]
    [InlineData("Dictionary<string, Dictionary<int, Product>>", "", "", "Dictionary<int, Product>", "")]
    [InlineData("Product?", "", "", "Product?", "")]
    public void QualifiersRewriteTheKeyType(string type, string attribute, string parts, string newType, string newAttribute)
    {
        // A new attribute goes last in the list.
        var expected = Shop(newType, attribute.Length > 0 ? newAttribute : "");
        if (attribute.Length == 0 && newAttribute.Length > 0)
        {
            expected = expected.Replace("From(Side.Top)]", $"From(Side.Top){newAttribute}]", StringComparison.Ordinal);
        }

        Assert.Equal(expected, Apply(Shop(type, attribute), new SetQualifierEdit(Id, Parts(parts))));
    }

    [Theory]
    [InlineData("string sku|string sku", "Two qualifiers are called 'sku'")]
    [InlineData("string 1a", "'1a' is not a C# identifier")]
    [InlineData("List< sku", "is not a C# type")]
    [InlineData("void", "void")]
    [InlineData("(int,int)", "one qualifier for each part")]
    [InlineData("string Item2|int b", "does not allow the name 'Item2'")]
    [InlineData("string ToString|int b", "does not allow the name 'ToString'")]
    public void WhatCSharpCannotSayIsRejected(string parts, string message)
    {
        var error = Fail(Shop("List<Product>"), new SetQualifierEdit(Id, Parts(parts)));

        Assert.Equal(ErrorCodes.InvalidEdit, error.Code);
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ANameNeedsAType() =>
        Assert.Contains("'sku' needs a type", Fail(Shop("Product"), new SetQualifierEdit(Id, [new QualifierPart(" ", "sku")])).Message, StringComparison.Ordinal);

    [Fact]
    public void OnlyFieldsAndPropertiesHaveQualifiers() =>
        Assert.Equal(ErrorCodes.InvalidEdit, Fail("using Csd;\nnamespace S;\npublic class Shop { public void M(); }\n", new SetQualifierEdit("S.Shop::M()", [new QualifierPart("int")])).Code);

    [Fact]
    public void QualifierMultiplicityAndNameAreOneBatch()
    {
        var text = Apply(Shop("Product"), new BatchEdit([
            new SetQualifierEdit(Id, [new QualifierPart("string", "sku")]),
            new SetMultiplicityEdit(Id, Multiplicity.Many),
            new RenameMemberEdit(Id, "BySku")]));

        Assert.Contains("[Composition, From(Side.Top), Qualifier(\"sku\")]\n    public Dictionary<string, List<Product>> BySku { get; } = []; // kept", text, StringComparison.Ordinal);
    }

    [Fact]
    public void RemovedAndSetToOneIsOneBatch()
    {
        var text = Apply(Shop("Dictionary<string, Product>", ", Qualifier(\"sku\")"), new BatchEdit([new SetQualifierEdit(Id, []), new SetMultiplicityEdit(Id, Multiplicity.One)]));

        Assert.Equal(Shop("Product"), text);
    }

    [Fact]
    public void MultiplicityArgumentsOfFormat01AreRemoved()
    {
        var text = Apply("using Csd;\n[diagram: Version(\"0.1\")]\nnamespace S;\npublic class Shop { [Aggregation(\"1..*\")] public List<Product> Products; }\npublic class Product { }\n", new SetQualifierEdit(Id, [new QualifierPart("int")]));

        Assert.Contains("[Aggregation] public Dictionary<int, Product> Products;", text, StringComparison.Ordinal);
    }
}

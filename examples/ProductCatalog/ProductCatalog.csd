// Templates and qualifiers in a .csd (format version 0.2): a small product catalog.
// Double-click the dashed box to change the type parameters, and a qualifier to change the qualifiers.

using Csd;
using System.Collections.Generic;
using System.Linq;

[diagram: Version("0.2"), Title("Product catalog"), ShowTemplateBoxes]

namespace Examples.ProductCatalog;

/// <summary>Something with an identity.</summary>
[Position(580, 60)]
public interface IEntity
{
    int Id { get; }
}

/// <summary>Stores entities by key. Its type parameters are drawn in the dashed box.</summary>
[Position(40, 60)]
public abstract class Repository<TKey, TItem>
    where TKey : notnull
    where TItem : class, IEntity
{
    public abstract TItem Find(TKey key);
    public abstract void Add(TItem item);
}

/// <summary>Binds both type parameters: see the label on its line.</summary>
[Position(40, 240)]
public abstract class ProductRepository : Repository<string, Product>
{
}

/// <summary>Finds products in three ways, each a qualified association.</summary>
[Position(40, 400), Size(140, 220)]
public class Catalog
{
    [Qualifier("sku"), From(Side.Right, 0.15), To(Side.Left, 0.15)]
    public Dictionary<string, Product> BySku { get; }

    [From(Side.Right, 0.5), To(Side.Left, 0.5)]
    public Dictionary<(string shelf, int slot), Product> ByPlace { get; }

    [Qualifier("category"), From(Side.Right, 0.85), To(Side.Left, 0.85)]
    public ILookup<string, Product> ByCategory { get; }
}

[Position(560, 400), Size(180, 220)]
public class Product : IEntity
{
    public int Id { get; }
    public string Name { get; set; }
    public decimal Price { get; set; }
}

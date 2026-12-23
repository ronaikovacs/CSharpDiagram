namespace Csd.Core.Model;

/// <summary>Generic type names read as collections and dictionaries (csd-syntax 5.1), shared by Diagram and Editing.</summary>
public static class CollectionNames
{
    private static readonly HashSet<string> Collections = new(StringComparer.Ordinal)
    {
        "IEnumerable", "ICollection", "IList", "List", "IReadOnlyList", "IReadOnlyCollection", "ISet", "IReadOnlySet",
        "HashSet", "SortedSet", "LinkedList", "Queue", "Stack", "Collection", "ReadOnlyCollection", "ObservableCollection",
        "ConcurrentBag", "ConcurrentQueue", "ConcurrentStack", "BlockingCollection", "IImmutableList", "ImmutableList",
        "ImmutableArray", "IImmutableSet", "ImmutableHashSet", "ImmutableSortedSet", "IAsyncEnumerable",
    };

    private static readonly HashSet<string> Dictionaries = new(StringComparer.Ordinal)
    {
        "Dictionary", "IDictionary", "IReadOnlyDictionary", "SortedDictionary", "SortedList", "ConcurrentDictionary",
        "IImmutableDictionary", "ImmutableDictionary", "ImmutableSortedDictionary", "FrozenDictionary",
    };

    /// <summary>True for a one-argument collection, by simple name (<c>List</c>, <c>IReadOnlyList</c> …).</summary>
    public static bool IsCollection(string simpleName) => Collections.Contains(simpleName);

    /// <summary>True for a two-argument dictionary, by simple name.</summary>
    public static bool IsDictionary(string simpleName) => Dictionaries.Contains(simpleName);

    /// <summary>True for <c>ILookup</c>: a key with many values, by simple name.</summary>
    public static bool IsLookup(string simpleName) => simpleName == "ILookup";
}

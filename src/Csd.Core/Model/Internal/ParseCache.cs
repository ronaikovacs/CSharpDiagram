namespace Csd.Core.Model.Internal;

/// <summary>
/// The models of the last few texts parsed (T-0104, D-190). One edit parses the same text many times, and the host then renders
/// the result again. Models are immutable, so they can be shared; the engine still keeps no document state (ADR 0004).
/// </summary>
internal static class ParseCache
{
    private const int Capacity = 8;
    private static readonly LinkedList<(string Text, CsdModel Model)> Entries = new();
    private static readonly Lock Gate = new();

    public static CsdModel GetOrParse(string text, Func<string, CsdModel> parse)
    {
        lock (Gate)
        {
            for (var node = Entries.First; node is not null; node = node.Next)
            {
                if (string.Equals(node.Value.Text, text, StringComparison.Ordinal))
                {
                    Entries.Remove(node);
                    Entries.AddFirst(node);
                    return node.Value.Model;
                }
            }
        }

        var model = parse(text);
        lock (Gate)
        {
            Entries.AddFirst((text, model));
            while (Entries.Count > Capacity)
            {
                Entries.RemoveLast();
            }
        }

        return model;
    }
}

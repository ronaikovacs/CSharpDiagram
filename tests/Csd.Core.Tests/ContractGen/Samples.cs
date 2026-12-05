using System.Text.Json;
using System.Text.Json.Serialization;

namespace Csd.Core.Tests.ContractGen.Samples;

/// <summary>A sample enum.</summary>
public enum SampleKind
{
    /// <summary>Two words.</summary>
    RecordStruct,

    /// <summary>One word.</summary>
    Plain,
}

/// <summary>A sample point.</summary>
/// <param name="X">The <c>x</c> value, see <see cref="SampleKind"/>.</param>
public sealed record SamplePoint(double X);

#pragma warning disable CS1573 // Only Name is documented, to test properties without docs.
/// <summary>A sample record.</summary>
/// <param name="Name">The name.</param>
public sealed record SampleRecord(
    string Name,
    int Count,
    bool Flag,
    IReadOnlyList<SamplePoint> Points,
    IReadOnlyList<int> Numbers,
    SampleKind Kind,
    string? Note = null,
    int? Limit = null,
    SamplePoint? Origin = null);
#pragma warning restore CS1573

/// <summary>A sample union.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(SampleCircle), "circle")]
[JsonDerivedType(typeof(SampleGroup), "group")]
public abstract record SampleShape;

/// <summary>A circle.</summary>
/// <param name="Radius">The radius.</param>
public sealed record SampleCircle(double Radius) : SampleShape;

/// <summary>A group of shapes.</summary>
/// <param name="Shapes">The shapes.</param>
public sealed record SampleGroup(IReadOnlyList<SampleShape> Shapes) : SampleShape;

/// <summary>Sample constants.</summary>
public static class SampleConstants
{
    /// <summary>A string.</summary>
    public const string Version = "1.0";

    /// <summary>A number.</summary>
    public const int Code = -32001;

    /// <summary>A list.</summary>
    public static IReadOnlyList<string> Supported { get; } = ["a", "b"];

    /// <summary>Not a constant type; left out.</summary>
    public static JsonSerializerOptions Options { get; } = new();
}

/// <summary>Only members of unsupported types; produces nothing.</summary>
public static class SampleNothing
{
    /// <summary>Left out.</summary>
    public static JsonSerializerOptions Options { get; } = new();
}

public sealed record SampleWithDictionary(IReadOnlyDictionary<string, int> Map);

public sealed record SampleGeneric<T>(T Value);

public sealed record SampleNullableWithoutDefault(string? Note);

public sealed record SampleDefaultNotNullable(int Count = 3);

public sealed record SampleWithArray(int[] Values);

public sealed record SampleReferencesUnknown(SamplePoint Point);

public record SampleNotSealed(int Value);

public sealed class SampleClass
{
    public int Value { get; init; }
}

public sealed record SampleNotPositional
{
    public int Value { get; init; }
}

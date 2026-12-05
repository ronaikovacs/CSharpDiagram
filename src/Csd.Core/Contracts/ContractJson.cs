using System.Text.Json;
using System.Text.Json.Serialization;

namespace Csd.Core.Contracts;

/// <summary>
/// Serializer options for all contract types (docs/diagram-contract.md 3, ADR 0007).
/// </summary>
/// <remarks>
/// camelCase properties and enum values, optional values omitted instead of <c>null</c>.
/// Reading is strict (diagram-contract 9.1): unknown properties, unknown discriminators, missing required
/// properties, <c>null</c> for non-nullable properties, property names in another case, numbers in strings and integer
/// enum values throw <see cref="JsonException"/>. A union object without its discriminator spelled exactly throws
/// <see cref="NotSupportedException"/>. Lenient: discriminators may come anywhere in the object, and enum names are read
/// case-insensitively (diagram-contract 3, 9.1).
/// </remarks>
public static class ContractJson
{
    /// <summary>The options to use for every contract (de)serialization. Do not modify.</summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = false,
            NumberHandling = JsonNumberHandling.Strict,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
            AllowOutOfOrderMetadataProperties = true,
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Csd.Core.Contracts;

/// <summary>Serializer options for the contract (diagram-contract 3).</summary>
public static class ContractJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,   // optionals omitted, never null
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
        AllowOutOfOrderMetadataProperties = true,     // TS may send "kind" anywhere in the object
        RespectNullableAnnotations = true,            // null for a non-nullable property throws
        RespectRequiredConstructorParameters = true,  // missing non-optional property throws
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };
}

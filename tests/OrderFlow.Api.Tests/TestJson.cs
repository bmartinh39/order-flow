using System.Text.Json;
using System.Text.Json.Serialization;

namespace OrderFlow.Api.Tests;

internal static class TestJson
{
    // Must match how the API serializes: camelCase names, enums as strings.
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}

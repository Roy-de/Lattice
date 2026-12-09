using System.Text.Json;
using System.Text.Json.Serialization;
using Lattice.SDUI.Definitions;

namespace Lattice.SDUI.Serialization;

public sealed class ScreenDefinitionSerializer
{
    private readonly JsonSerializerOptions _options;

    public ScreenDefinitionSerializer()
    {
        _options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };

        _options.Converters.Add(
            new JsonStringEnumConverter());
    }

    public string Serialize(ScreenDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return JsonSerializer.Serialize(
            definition,
            _options);
    }

    public ScreenDefinition Deserialize(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        return JsonSerializer.Deserialize<ScreenDefinition>(
                   json,
                   _options)
               ?? throw new JsonException(
                   "The screen definition could not be deserialized.");
    }
}
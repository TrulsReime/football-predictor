using System.Text.Json;
using System.Text.Json.Serialization;

namespace FootballPredictor.Cli;

/// <summary>Serializer settings for every JSON file the tool writes. The website reads the same format.</summary>
public static class Json
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        // A model with no scored matches reports NaN; write it as "NaN" instead of failing.
        NumberHandling = JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };
}

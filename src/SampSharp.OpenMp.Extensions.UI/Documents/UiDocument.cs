using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.SAMP.UI;

// The content of a *.ui.json file.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed class UiDocument
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    // The type of the model for which the view is designed. Used by editors.
    public string? Model { get; set; }

    public List<UiDocumentElement> Elements { get; set; } = [];

    // The type of the items of a list, or null if the type is not one.
    public static Type? ItemType(Type list)
    {
        return new[] { list }.Concat(list.GetInterfaces())
            .FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
            ?.GetGenericArguments()[0];
    }

    // Parts which elements of the type "include" and "repeat" show, by name.
    public Dictionary<string, UiDocumentComponent>? Components { get; set; }

    public static UiDocument Parse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<UiDocument>(json, _options) ?? throw new UiDocumentException("The view file is empty.");
        }
        catch (JsonException e)
        {
            throw new UiDocumentException($"The view file is not valid: {e.Message}", e);
        }
    }
}

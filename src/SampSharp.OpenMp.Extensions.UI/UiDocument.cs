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

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed class UiDocumentComponent
{
    // The parameters of the component, with the values which are used when an element gives none.
    public Dictionary<string, string>? Parameters { get; set; }

    public List<UiDocumentElement> Elements { get; set; } = [];
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed class UiDocumentElement
{
    public string? Type { get; set; }
    public UiNumber[]? Rect { get; set; }
    public string? Visible { get; set; }
    public string? Color { get; set; }
    public string? Text { get; set; }
    public string? Value { get; set; }
    public float? Max { get; set; }
    public string? Fill { get; set; }
    public string? Background { get; set; }
    public string? Caption { get; set; }
    public string? Click { get; set; }
    public string? Sprite { get; set; }
    public string? Model { get; set; }
    public float[]? Rotation { get; set; }
    public float? Zoom { get; set; }
    public int[]? VehicleColors { get; set; }
    public float? Height { get; set; }
    public string? Font { get; set; }
    public string? Align { get; set; }
    public int? Outline { get; set; }
    public int? Shadow { get; set; }
    public string? Box { get; set; }
    public float? LetterWidth { get; set; }
    public string? OutlineColor { get; set; }
    public bool? Proportional { get; set; }
    public string? Component { get; set; }
    public string? Source { get; set; }
    public int? Count { get; set; }
    public int? Columns { get; set; }
    public string? Enabled { get; set; }
    public Dictionary<string, string>? Parameters { get; set; }

    public UiDocumentElement Copy()
    {
        return (UiDocumentElement)MemberwiseClone();
    }
}

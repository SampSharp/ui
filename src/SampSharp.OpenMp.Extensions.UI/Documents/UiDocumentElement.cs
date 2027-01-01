using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.Extensions.UI;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed class UiDocumentElement
{
    public string? Type { get; set; }
    public UiNumber[]? Rect { get; set; }
    public string? Visible { get; set; }
    public string? Color { get; set; }
    public string? Text { get; set; }

    [JsonConverter(typeof(UiTextConverter))]
    public string? Value { get; set; }

    public float? Max { get; set; }
    public string? Fill { get; set; }
    public string? Background { get; set; }
    public string? Direction { get; set; }
    public float[]? Border { get; set; }
    public string? BorderColor { get; set; }
    public string? Caption { get; set; }
    public bool? Compact { get; set; }
    public string? Click { get; set; }
    public string? Sprite { get; set; }

    [JsonConverter(typeof(UiTextConverter))]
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
    public bool? Personal { get; set; }
    public Dictionary<string, string>? Parameters { get; set; }

    public UiDocumentElement Copy()
    {
        return (UiDocumentElement)MemberwiseClone();
    }
}

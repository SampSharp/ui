using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.Extensions.UI;

// A part of a view: in the "components" of a view file, or in a file of its own which several views can use.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed class UiDocumentComponent
{
    // The parameters of the component, with the values which are used when an element gives none.
    public Dictionary<string, string>? Parameters { get; set; }

    public List<UiDocumentElement> Elements { get; set; } = [];

    public static UiDocumentComponent Parse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<UiDocumentComponent>(json, UiDocument.Options) ??
                   throw new UiDocumentException("The component file is empty.");
        }
        catch (JsonException e)
        {
            throw new UiDocumentException($"The component file is not valid: {e.Message}", e);
        }
    }
}

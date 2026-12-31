using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.SAMP.UI;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed class UiDocumentComponent
{
    // The parameters of the component, with the values which are used when an element gives none.
    public Dictionary<string, string>? Parameters { get; set; }

    public List<UiDocumentElement> Elements { get; set; } = [];
}

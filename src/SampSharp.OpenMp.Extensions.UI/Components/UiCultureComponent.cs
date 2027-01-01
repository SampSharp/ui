using System.Globalization;

namespace SampSharp.Entities.Extensions.UI;

// The culture with which the views of a player are formatted.
internal sealed class UiCultureComponent : Component
{
    public CultureInfo Culture { get; set; } = CultureInfo.InvariantCulture;
}

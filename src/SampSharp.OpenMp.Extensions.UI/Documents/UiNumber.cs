using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.Extensions.UI;

// A number in a view file: fixed, or bound to a property of the model such as "{Width}".
[JsonConverter(typeof(UiNumberConverter))]
internal readonly record struct UiNumber(float Value, string? Binding = null)
{
    public static implicit operator UiNumber(float value)
    {
        return new UiNumber(value);
    }

    public override string ToString()
    {
        return Binding ?? Value.ToString(CultureInfo.InvariantCulture);
    }
}

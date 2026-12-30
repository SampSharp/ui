using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.SAMP.UI;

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

internal sealed class UiNumberConverter : JsonConverter<UiNumber>
{
    public override UiNumber Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType == JsonTokenType.String ? new UiNumber(0, reader.GetString()) : reader.GetSingle();
    }

    public override void Write(Utf8JsonWriter writer, UiNumber value, JsonSerializerOptions options)
    {
        if (value.Binding != null)
        {
            writer.WriteStringValue(value.Binding);
        }
        else
        {
            writer.WriteNumberValue(value.Value);
        }
    }
}

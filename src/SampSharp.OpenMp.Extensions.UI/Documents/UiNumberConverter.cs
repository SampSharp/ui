using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.Extensions.UI;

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

using System.Collections;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

// The sample model as JSON, in lines for the chat, so that the player knows which values a view can show. Models are not
// made to be serialized: actions are left out, and so is what a component has of its own.
internal static class SampleText
{
    private const int MaxDepth = 3;
    private const int MaxItems = 3;
    private const int MaxLines = 20;

    // The length of a client message.
    private const int MaxLength = 144;

    private static readonly JsonSerializerOptions _options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static IReadOnlyList<string> Lines(object sample)
    {
        var properties = Object(sample, 0, new HashSet<object>(ReferenceEqualityComparer.Instance));

        var lines = new List<string> { "{" };
        var last = properties.Count;

        foreach (var (name, value) in properties)
        {
            var line = $"  \"{name}\": {value?.ToJsonString(_options) ?? "null"}{(--last > 0 ? "," : string.Empty)}";
            lines.AddRange(line.Chunk(MaxLength).Select(x => new string(x)));
        }

        lines.Add("}");

        return lines.Count <= MaxLines ? lines : [.. lines.Take(MaxLines - 1), "..."];
    }

    private static JsonObject Object(object model, int depth, HashSet<object> parents)
    {
        parents.Add(model);
        var result = new JsonObject();

        foreach (var property in model.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetMethod is not { } getter || property.GetIndexParameters().Length > 0 ||
                getter.GetBaseDefinition().DeclaringType == typeof(Component) ||
                property.PropertyType.IsAssignableTo(typeof(Delegate)))
            {
                continue;
            }

            object? value;
            try
            {
                value = property.GetValue(model);
            }
            catch (TargetInvocationException)
            {
                value = null;
            }

            result[property.Name] = Node(value, depth, parents);
        }

        parents.Remove(model);
        return result;
    }

    private static JsonNode? Node(object? value, int depth, HashSet<object> parents)
    {
        switch (value)
        {
            case null:
                return null;
            case string text:
                return JsonValue.Create(text);
            case bool flag:
                return JsonValue.Create(flag);
            case Color color:
                return JsonValue.Create($"#{color.R:X2}{color.G:X2}{color.B:X2}{(color.A == 255 ? string.Empty : $"{color.A:X2}")}");
            case float number when float.IsFinite(number):
                return JsonValue.Create(number);
            case double number when double.IsFinite(number):
                return JsonValue.Create(number);
            case int or long or short or byte or uint or decimal:
                return JsonSerializer.SerializeToNode(value, value.GetType());
        }

        if (value.GetType().IsValueType)
        {
            return JsonValue.Create(value.ToString());
        }

        if (depth >= MaxDepth || parents.Contains(value))
        {
            return JsonValue.Create("...");
        }

        if (value is not IEnumerable items)
        {
            return Object(value, depth + 1, parents);
        }

        var all = items.Cast<object?>().ToList();
        var array = new JsonArray([.. all.Take(MaxItems).Select(x => Node(x, depth + 1, parents))]);

        if (all.Count > MaxItems)
        {
            array.Add(JsonValue.Create($"... {all.Count - MaxItems} more"));
        }

        return array;
    }
}

using System.Reflection;
using System.Text.RegularExpressions;

namespace SampSharp.Entities.Extensions.UI;

// Fills in the parameters of a component, written as {$name} in the texts of its elements.
internal static partial class UiParameters
{
    private static readonly PropertyInfo[] _texts = [.. typeof(UiDocumentElement)
        .GetProperties()
        .Where(x => x.PropertyType == typeof(string) && x.Name != nameof(UiDocumentElement.Type))];

    // The values for one use of a component: its defaults, replaced by what the element gives.
    public static IReadOnlyDictionary<string, string> Values(UiDocumentElement use, UiDocumentComponent component)
    {
        var values = new Dictionary<string, string>(component.Parameters ?? []);

        foreach (var (name, value) in use.Parameters ?? [])
        {
            if (!values.ContainsKey(name))
            {
                throw new UiDocumentException($"Component \"{use.Component}\" has no parameter \"{name}\".");
            }

            values[name] = value;
        }

        return values;
    }

    public static UiDocumentElement Apply(UiDocumentElement element, IReadOnlyDictionary<string, string> values)
    {
        var result = element.Copy();

        foreach (var property in _texts)
        {
            if (property.GetValue(result) is string text)
            {
                var filled = Fill(text, values);

                // A parameter which is left empty.
                property.SetValue(result, filled.Length == 0 && Placeholder().IsMatch(text) ? Empty(result.Type, property.Name) : filled);
            }
        }

        // A component may pass its parameters on to the components which it contains.
        result.Parameters = result.Parameters?.ToDictionary(x => x.Key, x => Fill(x.Value, values));
        return result;
    }

    private static string? Empty(string? type, string property)
    {
        const string transparent = "#00000000";

        return property switch
        {
            nameof(UiDocumentElement.Color) => type == "panel" ? transparent : null,
            nameof(UiDocumentElement.Background) => type == "button" ? transparent : null,
            nameof(UiDocumentElement.Fill) => transparent,
            nameof(UiDocumentElement.BorderColor) or nameof(UiDocumentElement.Box) or nameof(UiDocumentElement.OutlineColor) => null,
            // The game has no empty model; this one is a question mark.
            nameof(UiDocumentElement.Model) => "18631",
            _ => string.Empty
        };
    }

    private static string Fill(string text, IReadOnlyDictionary<string, string> values)
    {
        return Placeholder().Replace(text, match => values.TryGetValue(match.Groups[1].Value, out var value)
            ? value
            : throw new UiDocumentException($"There is no parameter \"{match.Groups[1].Value}\"."));
    }

    [GeneratedRegex(@"\{\$(\w+)\}")]
    private static partial Regex Placeholder();
}

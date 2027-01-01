using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.Extensions.UI.Editor;

// The properties of elements, and the parameters of components.
internal sealed partial class EditorDocument
{
    // The properties of which the value can be a parameter of a component.
    private static readonly string[] _parameterProperties =
        ["text", "caption", "color", "background", "fill", "borderColor", "box", "outlineColor", "sprite", "model", "click"];

    // The name of a property: for a parameter the kind of value which it is, followed by its name, such as "color$accent".
    public static string KindOf(string name)
    {
        return name.Split('$')[0];
    }

    // The parameters of the component which an element shows, with the values which they have there.
    public IReadOnlyList<(string Name, string? Value)> ParametersOf(UiDocumentElement element)
    {
        if (element.Component == null || _document.Components?.GetValueOrDefault(element.Component) is not { Parameters: { } parameters } component)
        {
            return [];
        }

        return [.. parameters.Select(x => ($"{Kind(x.Key)}${x.Key}", element.Parameters?.GetValueOrDefault(x.Key) ?? x.Value))];

        // The property which the parameter fills in, if it is all of it.
        string Kind(string parameter)
        {
            var use = $"{{${parameter}}}";
            var property = component.Elements.SelectMany(Properties).FirstOrDefault(x => x.Value == use).Name;

            return property != null && _parameterProperties.Contains(property) ? property : "text";
        }
    }

    // The properties of an element which can be made a parameter.
    public static IReadOnlyList<(string Name, string? Value)> ParameterCandidates(UiDocumentElement element)
    {
        return [.. Properties(element).Where(x => _parameterProperties.Contains(x.Name) && x.Value != null && !x.Value.StartsWith("{$", StringComparison.Ordinal))];
    }

    // In a component: the value of a property becomes the default of a new parameter, which the property then uses.
    public void MakeParameter(int index, string property, string name)
    {
        var component = Scope.Component!;

        ChangeDocument(document =>
        {
            var parameters = document.Components![component].Parameters ??= [];

            if (name.Length == 0 || !name.All(x => char.IsLetterOrDigit(x) || x == '_'))
            {
                throw new UiDocumentException("The name of a parameter consists of letters and digits.");
            }

            var element = ElementsOf(document)[index];

            if (!parameters.TryAdd(name, Properties(element).First(x => x.Name == property).Value!))
            {
                throw new UiDocumentException($"There already is a parameter \"{name}\".");
            }

            Apply(element, property, $"{{${name}}}");
        });
    }

    public void SetProperty(int index, string name, string value)
    {
        Change(elements => Apply(elements[index], name, value));
    }

    private static void Apply(UiDocumentElement element, string name, string value)
    {
        var text = value.Length == 0 ? null : value;

        if (name.Split('$') is [_, var parameter])
        {
            // Without a value the element uses the default.
            var parameters = new Dictionary<string, string>(element.Parameters ?? []);
            parameters.Remove(parameter);

            if (text != null)
            {
                parameters.Add(parameter, text);
            }

            element.Parameters = parameters.Count == 0 ? null : parameters;
            return;
        }

        switch (name)
        {
            case "rect":
                element.Rect = text?.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.StartsWith('{') ? new UiNumber(0, x) : Number(x))
                    .ToArray();
                break;
            case "text": element.Text = text; break;
            case "caption": element.Caption = text; break;
            case "color": element.Color = text; break;
            case "background": element.Background = text; break;
            case "fill": element.Fill = text; break;
            case "direction": element.Direction = text; break;
            case "border":
                element.Border = text?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Number).ToArray();
                break;
            case "borderColor": element.BorderColor = text; break;
            case "value": element.Value = text; break;
            case "max": element.Max = text == null ? null : Number(text); break;
            case "click": element.Click = text; break;
            case "visible": element.Visible = text; break;
            case "enabled": element.Enabled = text; break;
            case "font": element.Font = text; break;
            case "align": element.Align = text; break;
            case "height": element.Height = text == null ? null : Number(text); break;
            case "outline": element.Outline = text == null ? null : (int)Number(text); break;
            case "shadow": element.Shadow = text == null ? null : (int)Number(text); break;
            case "box": element.Box = text; break;
            case "letterWidth": element.LetterWidth = text == null ? null : Number(text); break;
            case "outlineColor": element.OutlineColor = text; break;
            case "proportional": element.Proportional = text == null ? null : text.Equals("true", StringComparison.OrdinalIgnoreCase); break;
            case "compact": element.Compact = text == null ? null : text.Equals("true", StringComparison.OrdinalIgnoreCase); break;
            case "sprite": element.Sprite = text; break;
            case "model": element.Model = text; break;
            case "zoom": element.Zoom = text == null ? null : Number(text); break;
            case "rotation":
                element.Rotation = text?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Number).ToArray();
                break;
            case "vehicleColors":
                element.VehicleColors = text?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => (int)Number(x)).ToArray();
                break;
            case "component": element.Component = text; break;
            case "source": element.Source = text; break;
            case "count": element.Count = text == null ? null : (int)Number(text); break;
            case "columns": element.Columns = text == null ? null : (int)Number(text); break;
            default: throw new UiDocumentException($"Unknown property \"{name}\".");
        }
    }

    // The preview as it would be with a changed property, without changing the document.
    public UiPrimitive[] PreviewWith(int index, params (string Name, string Value)[] changes)
    {
        var (document, preview) = (_document, Preview);
        _previewing = true;

        try
        {
            foreach (var (name, value) in changes)
            {
                SetProperty(index, name, value);
            }

            return Preview;
        }
        finally
        {
            (_document, Preview, _previewing) = (document, preview, false);
        }
    }

    public static IReadOnlyList<(string Name, string? Value)> Properties(UiDocumentElement element)
    {
        var rect = element.Rect == null ? null : string.Join(' ', element.Rect);

        var proportional = element.Proportional switch { true => "true", false => "false", null => null };

        (string, string?)[] specific = element.Type switch
        {
            "panel" => [("color", element.Color), ("click", element.Click), ("enabled", element.Enabled)],
            "sprite" => [("sprite", element.Sprite), ("color", element.Color), ("click", element.Click), ("enabled", element.Enabled)],
            "previewModel" =>
            [
                ("model", element.Model), ("rotation", Join(element.Rotation)), ("zoom", Text(element.Zoom)),
                ("vehicleColors", element.VehicleColors == null ? null : string.Join(' ', element.VehicleColors)),
                ("background", element.Background), ("color", element.Color), ("click", element.Click), ("enabled", element.Enabled)
            ],
            "text" =>
            [
                ("text", element.Text), ("color", element.Color), ("font", element.Font), ("align", element.Align),
                ("height", Text(element.Height)), ("outline", Text(element.Outline)), ("shadow", Text(element.Shadow)), ("box", element.Box),
                ("letterWidth", Text(element.LetterWidth)), ("outlineColor", element.OutlineColor), ("proportional", proportional)
            ],
            "progressBar" =>
            [
                ("value", element.Value), ("max", Text(element.Max)), ("fill", element.Fill),
                ("background", element.Background), ("direction", element.Direction), ("border", Join(element.Border)),
                ("borderColor", element.BorderColor)
            ],
            "button" =>
            [
                ("caption", element.Caption), ("click", element.Click), ("background", element.Background), ("font", element.Font),
                ("align", element.Align), ("height", Text(element.Height)), ("outline", Text(element.Outline)),
                ("shadow", Text(element.Shadow)), ("letterWidth", Text(element.LetterWidth)), ("outlineColor", element.OutlineColor),
                ("proportional", proportional), ("color", element.Color), ("enabled", element.Enabled),
                ("compact", element.Compact switch { true => "true", false => "false", null => null })
            ],
            "include" => [("component", element.Component), ("source", element.Source)],
            "repeat" =>
            [
                ("component", element.Component), ("source", element.Source), ("count", Text(element.Count)),
                ("columns", Text(element.Columns))
            ],
            _ => []
        };

        return [("rect", rect), .. specific, ("visible", element.Visible)];
    }

    private static string? Join(float[]? values)
    {
        return values == null ? null : string.Join(' ', values.Select(x => x.ToString(CultureInfo.InvariantCulture)));
    }

    private static string? Text<T>(T? value) where T : struct, IFormattable
    {
        return value?.ToString(null, CultureInfo.InvariantCulture);
    }

    public static bool TryParseNumber(string value, out float result)
    {
        return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result) && float.IsFinite(result);
    }

    private static float Number(string value)
    {
        return TryParseNumber(value, out var result) ? result : throw new UiDocumentException($"\"{value}\" is not a number.");
    }
}

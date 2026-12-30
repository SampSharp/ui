using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SampSharp.Entities.SAMP.UI.Editor;

// The document being edited. Every change is checked by loading it, so it can always be rendered and saved.
internal sealed class EditorDocument
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly Func<UiDocument, UiPrimitive[]> _render;
    private UiDocument _document;

    // The history of this session. A group of changes, such as a held movement key, is undone at once.
    private readonly Stack<UiDocument> _undo = new();
    private readonly Stack<UiDocument> _redo = new();
    private UiDocument _saved;
    private bool _grouping;
    private bool _grouped;
    private bool _previewing;

    // The value of a number for the sample model.
    private readonly Func<UiNumber, float> _resolve;

    private EditorDocument(UiDocument document, Func<UiDocument, UiPrimitive[]> render, Func<UiNumber, float> resolve, Type model)
    {
        _resolve = resolve;
        _document = document;
        _saved = document;
        _render = render;
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var properties = model.GetProperties(flags);
        Bindings = $"Properties: {string.Join(" ", properties.Select(x => $"{{{x.Name}}}"))}";
        ClickMethods = FindClickMethods(model);
        VisibleBindings = [.. properties.Where(x => x.PropertyType == typeof(bool)).Select(x => $"{{{x.Name}}}")];

        // Defaults for new elements.
        var numeric = properties.FirstOrDefault(x => x.PropertyType == typeof(float) || x.PropertyType == typeof(int));
        NumericBinding = numeric == null ? null : $"{{{numeric.Name}}}";
        ClickMethod = ClickMethods.Count == 0 ? null : ClickMethods[0];

        Preview = render(document);
    }

    public IReadOnlyList<UiDocumentElement> Elements => _document.Elements;

    // What the model offers, to show while editing.
    public string Bindings { get; }

    public string? NumericBinding { get; }

    public string? ClickMethod { get; }

    public IReadOnlyList<string> ClickMethods { get; }

    public IReadOnlyList<string> VisibleBindings { get; }

    public UiPrimitive[] Preview { get; private set; }

    public bool IsModified => !ReferenceEquals(_document, _saved);

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public static EditorDocument Load<TModel>(string? json, TModel sample) where TModel : class
    {
        var document = json == null ? new UiDocument { Model = typeof(TModel).FullName } : UiDocument.Parse(json);

        return new EditorDocument(document, x => UiDocumentLoader<TModel>.Load(x).Render(sample),
            x => UiDocumentLoader<TModel>.Coordinate(x)(sample), typeof(TModel));
    }

    // Where the element is for the sample model.
    public UiRect RectOf(UiDocumentElement element)
    {
        return element.Rect is [var x, var y, var width, var height]
            ? new UiRect(_resolve(x), _resolve(y), _resolve(width), _resolve(height))
            : default;
    }

    // The same methods as the document loader accepts.
    private static List<string> FindClickMethods(Type model)
    {
        var instance = typeof(UiInstance<>).MakeGenericType(model);

        return model.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .GroupBy(x => x.Name)
            .Where(x => x.Count() == 1)
            .Select(x => x.Single())
            .Where(x => !x.IsSpecialName && x.GetBaseDefinition().DeclaringType != typeof(object))
            .Where(x => x.GetParameters() is var parameters && parameters.Length <= 1 &&
                        parameters.All(p => p.ParameterType == typeof(Player) || p.ParameterType.IsAssignableFrom(instance)))
            .Select(x => x.Name)
            .ToList();
    }

    // Applies a change to a copy, which replaces the document only if it is valid.
    public void Change(Action<UiDocument> change)
    {
        var before = ToJson();
        var copy = UiDocument.Parse(before);
        change(copy);

        var preview = _render(copy);
        var previous = _document;
        _document = copy;

        if (ToJson() == before)
        {
            _document = previous;
            return;
        }

        Preview = preview;

        if (_previewing)
        {
            return;
        }

        if (!_grouping || !_grouped)
        {
            _undo.Push(previous);
        }

        _grouped = _grouping;
        _redo.Clear();
    }

    public void BeginGroup()
    {
        _grouping = true;
        _grouped = false;
    }

    public void EndGroup()
    {
        _grouping = false;
        _grouped = false;
    }

    public void Undo()
    {
        Restore(_undo, _redo);
    }

    public void Redo()
    {
        Restore(_redo, _undo);
    }

    private void Restore(Stack<UiDocument> from, Stack<UiDocument> to)
    {
        EndGroup();

        if (from.TryPop(out var document))
        {
            to.Push(_document);
            _document = document;
            Preview = _render(document);
        }
    }

    public void SetProperty(int index, string name, string value)
    {
        Change(document =>
        {
            var element = document.Elements[index];
            var text = value.Length == 0 ? null : value;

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
                case "value": element.Value = text; break;
                case "max": element.Max = text == null ? null : Number(text); break;
                case "click": element.Click = text; break;
                case "visible": element.Visible = text; break;
                case "font": element.Font = text; break;
                case "align": element.Align = text; break;
                case "height": element.Height = text == null ? null : Number(text); break;
                case "outline": element.Outline = text == null ? null : (int)Number(text); break;
                case "shadow": element.Shadow = text == null ? null : (int)Number(text); break;
                case "box": element.Box = text; break;
                case "letterWidth": element.LetterWidth = text == null ? null : Number(text); break;
                case "outlineColor": element.OutlineColor = text; break;
                case "proportional": element.Proportional = text == null ? null : text.Equals("true", StringComparison.OrdinalIgnoreCase); break;
                case "sprite": element.Sprite = text; break;
                case "model": element.Model = text; break;
                case "zoom": element.Zoom = text == null ? null : Number(text); break;
                case "rotation":
                    element.Rotation = text?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Number).ToArray();
                    break;
                case "vehicleColors":
                    element.VehicleColors = text?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => (int)Number(x)).ToArray();
                    break;
                default: throw new UiDocumentException($"Unknown property \"{name}\".");
            }
        });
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

        (string, string?)[] specific = element.Type switch
        {
            "panel" => [("color", element.Color)],
            "sprite" => [("sprite", element.Sprite), ("color", element.Color)],
            "previewModel" =>
            [
                ("model", element.Model), ("rotation", Join(element.Rotation)), ("zoom", element.Zoom?.ToString(CultureInfo.InvariantCulture)),
                ("vehicleColors", element.VehicleColors == null ? null : string.Join(' ', element.VehicleColors)),
                ("background", element.Background), ("color", element.Color)
            ],
            "text" =>
            [
                ("text", element.Text), ("color", element.Color), ("font", element.Font), ("align", element.Align),
                ("height", element.Height?.ToString(CultureInfo.InvariantCulture)), ("outline", element.Outline?.ToString(CultureInfo.InvariantCulture)),
                ("shadow", element.Shadow?.ToString(CultureInfo.InvariantCulture)), ("box", element.Box),
                ("letterWidth", element.LetterWidth?.ToString(CultureInfo.InvariantCulture)), ("outlineColor", element.OutlineColor),
                ("proportional", element.Proportional == null ? null : element.Proportional.Value ? "true" : "false")
            ],
            "progressBar" =>
            [
                ("value", element.Value), ("max", element.Max?.ToString(CultureInfo.InvariantCulture)), ("fill", element.Fill),
                ("background", element.Background)
            ],
            "button" =>
            [
                ("caption", element.Caption), ("click", element.Click), ("background", element.Background), ("font", element.Font),
                ("align", element.Align), ("height", element.Height?.ToString(CultureInfo.InvariantCulture)),
                ("outline", element.Outline?.ToString(CultureInfo.InvariantCulture)),
                ("shadow", element.Shadow?.ToString(CultureInfo.InvariantCulture)),
                ("letterWidth", element.LetterWidth?.ToString(CultureInfo.InvariantCulture)), ("outlineColor", element.OutlineColor),
                ("proportional", element.Proportional == null ? null : element.Proportional.Value ? "true" : "false")
            ],
            _ => []
        };

        return [("rect", rect), .. specific, ("visible", element.Visible)];
    }

    // One element per line, which keeps the file readable and the differences small. Comments are not preserved.
    public string ToJson()
    {
        var result = new StringBuilder("{\n");

        if (_document.Model != null)
        {
            result.Append("  \"model\": ").Append(JsonSerializer.Serialize(_document.Model, _options)).Append(",\n");
        }

        result.Append("  \"elements\": [");
        result.AppendJoin(',', _document.Elements.Select(x => "\n    " + JsonSerializer.Serialize(x, _options)));
        return result.Append("\n  ]\n}\n").ToString();
    }

    public void MarkSaved()
    {
        _saved = _document;
    }

    private static string? Join(float[]? values)
    {
        return values == null ? null : string.Join(' ', values.Select(x => x.ToString(CultureInfo.InvariantCulture)));
    }

    private static float Number(string value)
    {
        return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && float.IsFinite(result)
            ? result
            : throw new UiDocumentException($"\"{value}\" is not a number.");
    }
}

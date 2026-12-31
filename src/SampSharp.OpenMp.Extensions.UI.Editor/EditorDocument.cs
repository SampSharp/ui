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

    // The view, and the components which were opened from it.
    private readonly Stack<EditorScope> _scopes = new();

    private EditorDocument(UiDocument document, Func<UiDocument, UiPrimitive[]> render, EditorScope root)
    {
        _scopes.Push(root);
        _document = document;
        _saved = document;
        _render = render;
        Preview = render(document);
    }

    public IReadOnlyList<UiDocumentElement> Elements => ElementsOf(_document);

    public EditorScope Scope => _scopes.Peek();

    // What the model offers, to show while editing.
    public string Bindings => Scope.Bindings;

    public string? NumericBinding => Scope.NumericBinding;

    public string? ClickMethod => ClickMethods.Count == 0 ? null : ClickMethods[0];

    public IReadOnlyList<string> ClickMethods => Scope.ClickMethods;

    public IReadOnlyList<string> VisibleBindings => Scope.VisibleBindings;

    public UiPrimitive[] Preview { get; private set; }

    public bool IsModified => !ReferenceEquals(_document, _saved);

    // In a component only the changes which were made in it can be undone, so that it cannot disappear.
    private readonly Stack<int> _floors = new();

    public bool CanUndo => _undo.Count > (_floors.Count == 0 ? 0 : _floors.Peek());

    public bool CanRedo => _redo.Count > 0;

    public static EditorDocument Load<TModel>(string? json, TModel sample, UiPlaceholders? placeholders = null,
        Func<CultureInfo>? culture = null) where TModel : class
    {
        var document = json == null ? new UiDocument { Model = typeof(TModel).FullName } : UiDocument.Parse(json);

        return new EditorDocument(document, x =>
            {
                using var _ = new UiCulture(culture?.Invoke());
                return UiDocumentLoader<TModel>.Load(x, placeholders).Render(sample);
            },
            EditorScope.Root(sample, placeholders));
    }

    // Edits the component of an element, until Leave.
    public void Enter(int index)
    {
        var element = Elements[index];
        _scopes.Push(Scope.Enter(element, RectOf(element)));
        _floors.Push(_undo.Count);
        _redo.Clear();
        EndGroup();
    }

    public void Leave()
    {
        _scopes.Pop();
        _floors.Pop();
        EndGroup();
    }

    // Where the element is on the screen for the sample model.
    public UiRect RectOf(UiDocumentElement element)
    {
        var rect = LocalRectOf(element);
        return rect with { X = rect.X + Scope.Cell.X, Y = rect.Y + Scope.Cell.Y };
    }

    // As in the file: relative to the component which contains the element.
    public UiRect LocalRectOf(UiDocumentElement element)
    {
        var resolve = Scope.Resolve;

        return element.Rect is [var x, var y, var width, var height]
            ? new UiRect(resolve(x), resolve(y), resolve(width), resolve(height))
            : default;
    }

    private List<UiDocumentElement> ElementsOf(UiDocument document)
    {
        return Scope.Component is { } name ? document.Components![name].Elements : document.Elements;
    }

    // All the space which the element takes: for a list that of all its items, for which its rectangle is the first one.
    public UiRect BoundsOf(UiDocumentElement element)
    {
        var rect = RectOf(element);

        if (element is not { Type: "repeat", Count: { } count })
        {
            return rect;
        }

        var columns = Math.Clamp(element.Columns ?? 1, 1, count);
        var rows = (count + columns - 1) / columns;
        return rect with { Width = rect.Width * columns, Height = rect.Height * rows };
    }

    // Adds a copy of an element right above it, moved a bit so that both can be seen.
    public void Duplicate(int index)
    {
        const float offset = 10;

        var bounds = BoundsOf(Elements[index]);

        Change(elements =>
        {
            var copy = JsonSerializer.Deserialize<UiDocumentElement>(JsonSerializer.Serialize(elements[index], _options), _options)!;

            if (copy.Rect is [var x, var y, ..])
            {
                // A bound position stays bound. Without room on the screen, the copy goes the other way.
                copy.Rect[0] = x.Binding != null ? x : x.Value + (bounds.X + bounds.Width + offset > 640 ? -offset : offset);
                copy.Rect[1] = y.Binding != null ? y : y.Value + (bounds.Y + bounds.Height + offset > 448 ? -offset : offset);
            }

            elements.Insert(index + 1, copy);
        });
    }

    // Moves an element into a new component, and puts an element which shows it in its place: once, or for each item of a list.
    public void MakeComponent(int index, string name, string? list)
    {
        const int count = 4;
        const float gap = 2;

        ChangeDocument(document =>
        {
            var elements = ElementsOf(document);
            var element = elements[index];
            var components = document.Components ??= [];

            if (name.Length == 0 || components.ContainsKey(name))
            {
                throw new UiDocumentException(name.Length == 0 ? "A component needs a name." : $"There already is a component \"{name}\".");
            }

            var (x, y, width, height) = (element.Rect![0], element.Rect[1], element.Rect[2], element.Rect[3]);

            // Whether it is visible depends on the model of the view, so that stays outside the component.
            var shown = new UiDocumentElement
            {
                Type = list == null ? "include" : "repeat", Component = name, Source = list, Visible = element.Visible,
                Rect = [x, y, width, height]
            };

            if (list != null)
            {
                // The cells of the list are a bit apart.
                shown.Count = count;
                shown.Rect[2] = width.Binding != null ? width : width.Value + gap;
                shown.Rect[3] = height.Binding != null ? height : height.Value + gap;
            }

            element.Visible = null;
            element.Rect = [0, 0, width, height];
            components.Add(name, new UiDocumentComponent { Elements = [element] });
            elements[index] = shown;
        });
    }

    // The space which the elements of a component take from its corner. Bound values are not counted.
    public (float Width, float Height) SizeOf(string component)
    {
        var rects = _document.Components![component].Elements
            .Select(x => x.Rect)
            .Where(x => x != null && x.All(n => n.Binding == null))
            .Select(x => (Width: x![0].Value + x[2].Value, Height: x[1].Value + x[3].Value))
            .ToArray();

        return rects.Length == 0 ? (100, 20) : (rects.Max(x => x.Width), rects.Max(x => x.Height));
    }

    // The components which no element of the view shows, also not through another component.
    public IReadOnlyList<string> UnusedComponents => Unused(_document);

    public void RemoveUnusedComponents()
    {
        ChangeDocument(document =>
        {
            foreach (var name in Unused(document))
            {
                document.Components!.Remove(name);
            }
        });
    }

    private static List<string> Unused(UiDocument document)
    {
        var used = new HashSet<string>();
        Visit(document.Elements);
        return [.. document.Components?.Keys.Where(x => !used.Contains(x)) ?? []];

        void Visit(List<UiDocumentElement> elements)
        {
            foreach (var element in elements)
            {
                if (element.Component is { } name && used.Add(name) && document.Components?.GetValueOrDefault(name) is { } component)
                {
                    Visit(component.Elements);
                }
            }
        }
    }

    // Changes the elements which are being edited.
    public void Change(Action<List<UiDocumentElement>> change)
    {
        ChangeDocument(x => change(ElementsOf(x)));
    }

    // Applies a change to a copy, which replaces the document only if it is valid.
    private void ChangeDocument(Action<UiDocument> change)
    {
        var before = ToJson(_document);
        var copy = UiDocument.Parse(before);
        change(copy);

        var preview = _render(copy);
        if (ToJson(copy) == before)
        {
            return;
        }

        var previous = _document;
        _document = copy;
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
        if (CanUndo)
        {
            Restore(_undo, _redo);
        }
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

    // The properties of which the value can be a parameter of a component.
    private static readonly string[] _parameterProperties =
        ["text", "caption", "color", "background", "fill", "box", "outlineColor", "sprite", "model", "click"];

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
                ("background", element.Background)
            ],
            "button" =>
            [
                ("caption", element.Caption), ("click", element.Click), ("background", element.Background), ("font", element.Font),
                ("align", element.Align), ("height", Text(element.Height)), ("outline", Text(element.Outline)),
                ("shadow", Text(element.Shadow)), ("letterWidth", Text(element.LetterWidth)), ("outlineColor", element.OutlineColor),
                ("proportional", proportional), ("color", element.Color), ("enabled", element.Enabled)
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

    // One element per line, which keeps the file readable and the differences small. Comments are not preserved.
    public string ToJson()
    {
        return ToJson(_document);
    }

    private static string ToJson(UiDocument document)
    {
        var result = new StringBuilder("{\n");

        if (document.Model != null)
        {
            result.Append("  \"model\": ").Append(JsonSerializer.Serialize(document.Model, _options)).Append(",\n");
        }

        result.Append("  \"elements\": [");
        AppendElements(result, document.Elements, "    ");
        result.Append("\n  ]");

        if (document.Components is { Count: > 0 } components)
        {
            result.Append(",\n  \"components\": {");
            var separator = string.Empty;

            foreach (var (name, component) in components)
            {
                result.Append(separator).Append("\n    ").Append(JsonSerializer.Serialize(name, _options)).Append(": {\n      ");

                if (component.Parameters is { Count: > 0 } parameters)
                {
                    result.Append("\"parameters\": ").Append(JsonSerializer.Serialize(parameters, _options)).Append(",\n      ");
                }

                result.Append("\"elements\": [");
                AppendElements(result, component.Elements, "        ");
                result.Append("\n      ]\n    }");
                separator = ",";
            }

            result.Append("\n  }");
        }

        return result.Append("\n}\n").ToString();
    }

    private static void AppendElements(StringBuilder result, List<UiDocumentElement> elements, string indent)
    {
        result.AppendJoin(',', elements.Select(x => "\n" + indent + JsonSerializer.Serialize(x, _options)));
    }

    public IReadOnlyList<string> ComponentNames => [.. _document.Components?.Keys ?? Enumerable.Empty<string>()];

    public void MarkSaved()
    {
        _saved = _document;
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

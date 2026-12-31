using System.Globalization;
using System.Numerics;
using System.Reflection;

namespace SampSharp.Entities.SAMP.UI;

// Builds a view from a document, using the same builder as handwritten views.
internal static class UiDocumentLoader<TModel> where TModel : class
{
    private const int MaxCount = 256;

    private static readonly Type[] _numbers =
        [typeof(float), typeof(double), typeof(int), typeof(long), typeof(short), typeof(byte), typeof(uint), typeof(decimal)];

    public static UiView<TModel> Load(UiDocument document)
    {
        return Load(document, document.Elements, []);
    }

    // The components which contain these elements, to refuse one which contains itself.
    private static UiView<TModel> Load(UiDocument document, List<UiDocumentElement> elements, IReadOnlyList<string> containers)
    {
        return UiView.Create<TModel>(ui =>
        {
            for (var i = 0; i < elements.Count; i++)
            {
                try
                {
                    Add(ui, document, elements[i], containers);
                }
                catch (UiDocumentException e)
                {
                    throw new UiDocumentException($"Element {i + 1}: {e.Message}", e);
                }
            }
        });
    }

    public static Func<TModel, float> Coordinate(UiNumber number)
    {
        if (number.Binding == null)
        {
            return _ => number.Value;
        }

        return UiBindings<TModel>.Value(number.Binding, Convert.ToSingle, _numbers);
    }

    private static void Add(UiViewBuilder<TModel> ui, UiDocument document, UiDocumentElement element, IReadOnlyList<string> containers)
    {
        if (element.Rect is not [var x, var y, var width, var height])
        {
            throw new UiDocumentException("\"rect\" must be [x, y, width, height].");
        }

        UiValue<TModel, UiRect> rect = new UiRect(x.Value, y.Value, width.Value, height.Value);

        if (element.Rect.Any(n => n.Binding != null))
        {
            var (getX, getY, getWidth, getHeight) = (Coordinate(x), Coordinate(y), Coordinate(width), Coordinate(height));
            rect = (Func<TModel, UiRect>)(model => new UiRect(getX(model), getY(model), getWidth(model), getHeight(model)));
        }

        var visible = element.Visible == null
            ? null
            : UiBindings<TModel>.Value(element.Visible, v => (bool)v, typeof(bool));

        var enabled = element.Enabled == null
            ? null
            : UiBindings<TModel>.Value(element.Enabled, v => (bool)v, typeof(bool));
        var click = element.Click == null ? null : UiBindings<TModel>.Click(element.Click);

        switch (element.Type)
        {
            case "panel":
                ui.Panel(rect, ColorValue(Required(element.Color, "color")), visible, click, enabled);
                break;
            case "text":
                ui.Text(rect, UiBindings<TModel>.Text(Required(element.Text, "text")), Style(element, TextDrawAlignment.Left),
                    element.Color == null ? default(UiValue<TModel, Color>?) : ColorValue(element.Color), visible,
                    element.Height == null);
                break;
            case "progressBar":
                var max = element.Max ?? 1;
                var value = UiBindings<TModel>.Value(Required(element.Value, "value"), Convert.ToSingle, _numbers);
                ui.ProgressBar(rect, model => value(model) / max, ColorValue(Required(element.Fill, "fill")),
                    ParseColor(Required(element.Background, "background")), visible);
                break;
            case "button":
                ui.Button(rect, UiBindings<TModel>.Text(Required(element.Caption, "caption")),
                    click ?? throw new UiDocumentException("\"click\" is required."),
                    ColorValue(Required(element.Background, "background")), Style(element, TextDrawAlignment.Center), visible,
                    element.Color == null ? default(UiValue<TModel, Color>?) : ColorValue(element.Color), enabled);
                break;
            case "sprite":
                ui.Sprite(rect, UiBindings<TModel>.Text(Required(element.Sprite, "sprite")),
                    element.Color == null ? default(UiValue<TModel, Color>?) : ColorValue(element.Color), visible, click, enabled);
                break;
            case "previewModel":
                ui.PreviewModel(rect, ModelValue(Required(element.Model, "model")), Preview(element),
                    element.Color == null ? default(UiValue<TModel, Color>?) : ColorValue(element.Color), visible, click, enabled);
                break;
            case "include" or "repeat":
                AddComponent(ui, document, element, rect, visible, containers);
                break;
            default:
                throw new UiDocumentException($"Unknown type \"{element.Type}\".");
        }
    }

    private static void AddComponent(UiViewBuilder<TModel> ui, UiDocument document, UiDocumentElement element,
        UiValue<TModel, UiRect> rect, Func<TModel, bool>? visible, IReadOnlyList<string> containers)
    {
        var name = Required(element.Component, "component");

        if (document.Components == null || !document.Components.TryGetValue(name, out var component))
        {
            throw new UiDocumentException($"There is no component \"{name}\".");
        }

        if (containers.Contains(name))
        {
            throw new UiDocumentException($"Component \"{name}\" contains itself.");
        }

        var repeat = element.Type == "repeat";
        var source = repeat || element.Source != null ? UiBindings<TModel>.Property(Braced(Required(element.Source, "source"))) : null;
        var type = source?.PropertyType ?? typeof(TModel);

        if (repeat)
        {
            type = UiDocument.ItemType(type) ?? throw new UiDocumentException($"\"{element.Source}\" is not a list.");
        }

        if (type.IsValueType || type == typeof(string))
        {
            throw new UiDocumentException($"A component cannot show a {type.Name}.");
        }

        var method = typeof(UiDocumentLoader<TModel>)
            .GetMethod(repeat ? nameof(Repeat) : nameof(Include), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(type);

        method.Invoke(null, BindingFlags.DoNotWrapExceptions, null,
            [ui, document, element, component, rect, visible, source, containers.Append(name).ToArray()], null);
    }

    private static void Include<TChild>(UiViewBuilder<TModel> ui, UiDocument document, UiDocumentElement element,
        UiDocumentComponent component, UiValue<TModel, UiRect> rect, Func<TModel, bool>? visible, PropertyInfo? source,
        IReadOnlyList<string> containers) where TChild : class
    {
        var view = Component<TChild>(document, element, component, containers);

        ui.Include(view, model => (TChild?)(source == null ? model : source.GetValue(model)),
            ui.Bind(model => Origin(rect.Get(model))), visible);
    }

    // The rectangle is that of the first item; the others follow it in a grid.
    private static void Repeat<TChild>(UiViewBuilder<TModel> ui, UiDocument document, UiDocumentElement element,
        UiDocumentComponent component, UiValue<TModel, UiRect> rect, Func<TModel, bool>? visible, PropertyInfo source,
        IReadOnlyList<string> containers) where TChild : class
    {
        var count = element.Count ?? throw new UiDocumentException("\"count\" is required.");
        var columns = element.Columns ?? 1;

        if (count is < 1 or > MaxCount || columns < 1)
        {
            throw new UiDocumentException($"\"count\" must be 1 to {MaxCount} and \"columns\" at least 1.");
        }

        var view = Component<TChild>(document, element, component, containers);

        for (var i = 0; i < count; i++)
        {
            var index = i;

            ui.Include(view,
                model => source.GetValue(model) is IReadOnlyList<TChild> items && index < items.Count ? items[index] : null,
                ui.Bind(model =>
                {
                    var cell = rect.Get(model);
                    return Origin(cell) + new Vector2(index % columns * cell.Width, index / columns * cell.Height);
                }), visible);
        }
    }

    private static UiView<TChild> Component<TChild>(UiDocument document, UiDocumentElement element, UiDocumentComponent component,
        IReadOnlyList<string> containers) where TChild : class
    {
        var values = UiParameters.Values(element, component);

        try
        {
            return UiDocumentLoader<TChild>.Load(document, [.. component.Elements.Select(x => UiParameters.Apply(x, values))], containers);
        }
        catch (UiDocumentException e)
        {
            throw new UiDocumentException($"Component \"{element.Component}\": {e.Message}", e);
        }
    }

    private static Vector2 Origin(UiRect rect)
    {
        return new Vector2(rect.X, rect.Y);
    }

    // The name in a binding such as "{Items}".
    private static string Braced(string expression)
    {
        return expression is ['{', .. var name, '}'] && name.Length > 0
            ? name
            : throw new UiDocumentException($"Expected a binding such as \"{{Name}}\" instead of \"{expression}\".");
    }

    // A model ID such as "411", or a binding such as "{Vehicle}".
    private static UiValue<TModel, int> ModelValue(string value)
    {
        if (value.StartsWith('{'))
        {
            return UiBindings<TModel>.Value(value, Convert.ToInt32, _numbers);
        }

        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? id
            : throw new UiDocumentException($"\"{value}\" is not a model ID or a binding.");
    }

    private static UiPreviewOptions Preview(UiDocumentElement element)
    {
        var options = new UiPreviewOptions();

        if (element.Rotation != null)
        {
            options = element.Rotation is [var x, var y, var z]
                ? options with { Rotation = new Vector3(x, y, z) }
                : throw new UiDocumentException("\"rotation\" must be [x, y, z].");
        }

        if (element.VehicleColors != null)
        {
            options = element.VehicleColors is [var first, var second]
                ? options with { VehicleColors = (first, second) }
                : throw new UiDocumentException("\"vehicleColors\" must be [first, second].");
        }

        return options with
        {
            Background = element.Background == null ? options.Background : ParseColor(element.Background),
            Zoom = element.Zoom ?? options.Zoom
        };
    }

    private static string Required(string? value, string name)
    {
        return value ?? throw new UiDocumentException($"\"{name}\" is required.");
    }

    private static UiValue<TModel, Color> ColorValue(string value)
    {
        return value.StartsWith('{')
            ? UiBindings<TModel>.Value(value, v => (Color)v, typeof(Color))
            : ParseColor(value);
    }

    private static Color ParseColor(string value)
    {
        var digits = value.StartsWith('#') ? value[1..] : string.Empty;

        if (digits.Length is not (6 or 8) || !digits.All(char.IsAsciiHexDigit))
        {
            throw new UiDocumentException($"\"{value}\" is not a color such as \"#RRGGBB\" or \"#RRGGBBAA\".");
        }

        return Color.FromString(digits, digits.Length == 6 ? ColorFormat.RGB : ColorFormat.RGBA);
    }

    private static UiTextStyle Style(UiDocumentElement element, TextDrawAlignment alignment)
    {
        var style = new UiTextStyle { Alignment = alignment };

        return style with
        {
            Height = element.Height ?? (element.Type == "text" ? element.Rect![3].Value : style.Height),
            Font = element.Font == null ? style.Font : ParseEnum<TextDrawFont>(element.Font),
            Alignment = element.Align == null ? alignment : ParseEnum<TextDrawAlignment>(element.Align),
            Outline = element.Outline ?? style.Outline,
            Shadow = element.Shadow ?? style.Shadow,
            BoxColor = element.Box == null ? null : ParseColor(element.Box),
            LetterWidth = element.LetterWidth,
            OutlineColor = element.OutlineColor == null ? null : ParseColor(element.OutlineColor),
            Proportional = element.Proportional
        };
    }

    private static T ParseEnum<T>(string value) where T : struct, Enum
    {
        return Enum.TryParse<T>(value, true, out var result) && Enum.IsDefined(result)
            ? result
            : throw new UiDocumentException($"\"{value}\" is not a {typeof(T).Name}.");
    }
}

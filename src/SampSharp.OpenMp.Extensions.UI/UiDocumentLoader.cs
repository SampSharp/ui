namespace SampSharp.Entities.SAMP.UI;

// Builds a view from a document, using the same builder as handwritten views.
internal static class UiDocumentLoader<TModel> where TModel : class
{
    private static readonly Type[] _numbers =
        [typeof(float), typeof(double), typeof(int), typeof(long), typeof(short), typeof(byte), typeof(uint), typeof(decimal)];

    public static UiView<TModel> Load(UiDocument document)
    {
        return UiView.Create<TModel>(ui =>
        {
            for (var i = 0; i < document.Elements.Count; i++)
            {
                try
                {
                    Add(ui, document.Elements[i]);
                }
                catch (UiDocumentException e)
                {
                    throw new UiDocumentException($"Element {i + 1}: {e.Message}", e);
                }
            }
        });
    }

    private static void Add(UiViewBuilder<TModel> ui, UiDocumentElement element)
    {
        if (element.Rect is not [var x, var y, var width, var height])
        {
            throw new UiDocumentException("\"rect\" must be [x, y, width, height].");
        }

        var rect = new UiRect(x, y, width, height);
        var visible = element.Visible == null
            ? null
            : UiBindings<TModel>.Value(element.Visible, v => (bool)v, typeof(bool));

        switch (element.Type)
        {
            case "panel":
                ui.Panel(rect, ColorValue(Required(element.Color, "color")), visible);
                break;
            case "text":
                ui.Text(rect, UiBindings<TModel>.Text(Required(element.Text, "text")), Style(element, TextDrawAlignment.Left),
                    element.Color == null ? default(UiValue<TModel, Color>?) : ColorValue(element.Color), visible);
                break;
            case "progressBar":
                var max = element.Max ?? 1;
                var value = UiBindings<TModel>.Value(Required(element.Value, "value"), Convert.ToSingle, _numbers);
                ui.ProgressBar(rect, model => value(model) / max, ColorValue(Required(element.Fill, "fill")),
                    ParseColor(Required(element.Background, "background")), visible);
                break;
            case "button":
                ui.Button(rect, UiBindings<TModel>.Text(Required(element.Caption, "caption")),
                    UiBindings<TModel>.Click(Required(element.Click, "click")), ColorValue(Required(element.Background, "background")),
                    Style(element, TextDrawAlignment.Center), visible);
                break;
            default:
                throw new UiDocumentException($"Unknown type \"{element.Type}\".");
        }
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
            Height = element.Height ?? (element.Type == "text" ? element.Rect![3] : style.Height),
            Font = element.Font == null ? style.Font : ParseEnum<TextDrawFont>(element.Font),
            Alignment = element.Align == null ? alignment : ParseEnum<TextDrawAlignment>(element.Align),
            Outline = element.Outline ?? style.Outline,
            Shadow = element.Shadow ?? style.Shadow
        };
    }

    private static T ParseEnum<T>(string value) where T : struct, Enum
    {
        return Enum.TryParse<T>(value, true, out var result) && Enum.IsDefined(result)
            ? result
            : throw new UiDocumentException($"\"{value}\" is not a {typeof(T).Name}.");
    }
}

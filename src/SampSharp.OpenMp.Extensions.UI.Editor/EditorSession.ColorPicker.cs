namespace SampSharp.Entities.SAMP.UI.Editor;

// A grid of colors to click, the recently used ones and a way to type a value.
internal sealed partial class EditorSession
{
    private const int MaxRecentColors = 8;

    private static readonly string[] _palette =
    [
        "#000000", "#202020", "#404040", "#606060", "#808080", "#A0A0A0", "#C0C0C0", "#FFFFFF",
        "#E53935", "#FB8C00", "#FDD835", "#43A047", "#00ACC1", "#1E88E5", "#5E35B1", "#D81B60",
        "#7F0000", "#8D4E00", "#8D7A00", "#1B5E20", "#006064", "#0D47A1", "#311B92", "#880E4F",
        "#00000040", "#00000080", "#000000A0", "#000000C0", "#FFFFFF40", "#FFFFFF80", "#FFFFFFA0", "#FFFFFFC0"
    ];


    private (string Name, string? Value) _pickerProperty;
    // The color which is shown, but not applied until it is confirmed; empty to remove the color.
    private string? _pickedColor;

    private void ShowColorPicker((string Name, string? Value) property)
    {
        _pickerProperty = property;
        _pickedColor = null;
        EnterPointerMode(EditorMode.ColorPicker);
    }

    private (UiPrimitive[], UiContent) BuildColorPicker()
    {
        var preview = _pickedColor == null ? _document.Preview : _document.PreviewWith(_selected, (_pickerProperty.Name, _pickedColor));
        var property = _pickerProperty;
        var was = string.IsNullOrEmpty(property.Value) ? "none" : property.Value;
        var title = _pickedColor == null
            ? $"{Caption(property.Name)}: {was}"
            : $"{Caption(property.Name)}: {(_pickedColor.Length == 0 ? "none" : _pickedColor)} (was {was})";

        // A swatch of the color from before; hidden for "none" and bindings.
        var previous = was.StartsWith('#') ? ParseColor(was) : (Color?)null;

        // Marked in the palette, or otherwise among the recent colors.
        var palette = _palette.Select(x => Swatch(x, x == _pickedColor)).ToList();
        var recent = Enumerable.Range(0, MaxRecentColors)
            .Select(i => i < _recentColors.Count
                ? Swatch(_recentColors[i], _recentColors[i] == _pickedColor && !_palette.Contains(_pickedColor))
                : new SwatchModel(new Color(255, 255, 255, 20), false, null))
            .ToList();

        List<ButtonModel> buttons =
        [
            ButtonModel.Panel(new UiRect(11, 170, 62, 16), "Confirm", _pickedColor == null ? null : ConfirmColor),
            ButtonModel.Panel(new UiRect(80, 170, 62, 16), "Custom",
                () => ShowPropertyInput(property, () => EnterPointerMode(EditorMode.ColorPicker))),
            ButtonModel.Panel(new UiRect(149, 170, 62, 16), "Back", EnterCursor)
        ];

        if (IsOptionalColor(property.Name))
        {
            buttons.Add(ButtonModel.Panel(new UiRect(218, 170, 62, 16), "None", () => PickColor(string.Empty)));
        }

        var model = new ColorPickerModel(title, previous ?? default, _pickedColor != null && previous != null, palette, recent, buttons);

        return (preview, EditorViews.ColorPicker(model, PanelPosition(20, 330, 110)));
    }

    private SwatchModel Swatch(string value, bool marked)
    {
        return new SwatchModel(ParseColor(value), marked, () => PickColor(value));
    }

    private static Color ParseColor(string value)
    {
        var digits = value[1..];
        return Color.FromString(digits, digits.Length == 6 ? ColorFormat.RGB : ColorFormat.RGBA);
    }

    private bool IsOptionalColor(string name)
    {
        // Without a value a parameter has its default.
        return name switch
        {
            _ when name.Contains('$') => true,
            "fill" => false,
            "background" => Element?.Type == "previewModel",
            "color" => Element?.Type != "panel",
            _ => true
        };
    }

    private void PickColor(string value)
    {
        _pickedColor = value;
        Render();
    }

    private void ConfirmColor()
    {
        var name = _pickerProperty.Name;
        var value = _pickedColor!;
        EnterCursor();
        SetColor(name, value);
    }

    private void SetColor(string name, string value)
    {
        TryChange(() =>
        {
            _document.SetProperty(_selected, name, value);
            Remember(value);
        });

        Render();
    }

    // Bindings and removed values are not colors to offer again.
    private void Remember(string value)
    {
        if (!value.StartsWith('#'))
        {
            return;
        }

        var color = value.ToUpperInvariant();
        _recentColors.Remove(color);
        _recentColors.Insert(0, color);

        if (_recentColors.Count > MaxRecentColors)
        {
            _recentColors.RemoveAt(MaxRecentColors);
        }
    }
}

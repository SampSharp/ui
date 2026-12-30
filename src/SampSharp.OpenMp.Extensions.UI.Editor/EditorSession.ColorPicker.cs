namespace SampSharp.Entities.SAMP.UI.Editor;

// A grid of colors to click, the recently used ones and a way to type a value.
internal sealed partial class EditorSession
{
    private const int MaxRecentColors = 8;

    // The panel, the grid, the recent colors, the marker, the labels and the buttons.
    private const int PickerTextDraws = 60;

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
        ResumeColorPicker();
    }

    private void ResumeColorPicker()
    {
        Mode = EditorMode.ColorPicker;
        Render();
        _player.SelectTextDraw(Hover);
    }

    private List<(UiPrimitive, Action?)> BuildColorPicker()
    {
        var items = new List<(UiPrimitive, Action?)>();
        var preview = _pickedColor == null ? _document.Preview : _document.PreviewWith(_selected, (_pickerProperty.Name, _pickedColor));
        items.AddRange(preview.Take(MaxTextDraws - PickerTextDraws).Select(x => (x with { Selectable = false }, (Action?)null)));
        UiRect marked = default;

        // On the other side of the screen than the element.
        var element = Element == null ? default : RectOf(Element);
        var left = element.X + element.Width / 2 < ScreenWidth / 2 ? 330f : 20f;
        const float top = 110;

        items.Add((UiPrimitive.Rectangle(new UiRect(left, top, 290, 200), new Color(20, 20, 30, 230), true), null));
        var was = string.IsNullOrEmpty(_pickerProperty.Value) ? "none" : _pickerProperty.Value;
        var title = _pickedColor == null
            ? $"{Caption(_pickerProperty.Name)}: {was}"
            : $"{Caption(_pickerProperty.Name)}: {(_pickedColor.Length == 0 ? "none" : _pickedColor)} (was {was})";
        AddLabel(items, new UiRect(left + 5, top + 6, 250, 9), title);

        // A swatch of the color from before; hidden for "none" and bindings. Always there, like the marker.
        var previous = was.StartsWith('#') ? was[1..] : null;
        var previousColor = previous == null ? default : Color.FromString(previous, previous.Length == 6 ? ColorFormat.RGB : ColorFormat.RGBA);
        items.Add((UiPrimitive.Rectangle(new UiRect(left + 260, top + 4, 22, 13), previousColor, _pickedColor != null && previous != null), null));

        for (var i = 0; i < _palette.Length; i++)
        {
            var rect = new UiRect(left + 11 + i % 8 * 34, top + 22 + i / 8 * 22, 30, 18);
            marked = _palette[i] == _pickedColor ? rect : marked;
            AddSwatch(items, rect, _palette[i]);
        }

        AddLabel(items, new UiRect(left + 5, top + 114, 280, 8), "Recently used");

        for (var i = 0; i < MaxRecentColors; i++)
        {
            var rect = new UiRect(left + 11 + i * 34, top + 128, 30, 18);

            if (i < _recentColors.Count)
            {
                marked = marked == default && _recentColors[i] == _pickedColor ? rect : marked;
                AddSwatch(items, rect, _recentColors[i]);
            }
            else
            {
                items.Add((UiPrimitive.Rectangle(rect, new Color(255, 255, 255, 20), true), null));
            }
        }

        var property = _pickerProperty;
        AddMarker(items, marked);

        AddPickerButton(items, new UiRect(left + 11, top + 170, 62, 16), "Confirm", _pickedColor == null ? null : ConfirmColor);
        AddPickerButton(items, new UiRect(left + 80, top + 170, 62, 16), "Custom", () => ShowPropertyInput(property, ResumeColorPicker));
        AddPickerButton(items, new UiRect(left + 149, top + 170, 62, 16), "Back", EnterCursor);

        if (IsOptionalColor(property.Name))
        {
            AddPickerButton(items, new UiRect(left + 218, top + 170, 62, 16), "None", () => PickColor(string.Empty));
        }

        return items;
    }

    // The outline of the picked cell, always there so that the number of text draws does not change.
    private static void AddMarker(List<(UiPrimitive, Action?)> items, UiRect marked)
    {
        var visible = marked != default;
        items.Add((UiPrimitive.Rectangle(marked with { Y = marked.Y - 2, Height = 2 }, Color.White, visible), null));
        items.Add((UiPrimitive.Rectangle(marked with { Y = marked.Y + marked.Height, Height = 2 }, Color.White, visible), null));
        items.Add((UiPrimitive.Rectangle(marked with { X = marked.X - 2, Width = 2 }, Color.White, visible), null));
        items.Add((UiPrimitive.Rectangle(marked with { X = marked.X + marked.Width, Width = 2 }, Color.White, visible), null));
    }

    private void AddSwatch(List<(UiPrimitive, Action?)> items, UiRect rect, string value)
    {
        var digits = value[1..];
        var color = Color.FromString(digits, digits.Length == 6 ? ColorFormat.RGB : ColorFormat.RGBA);

        items.Add((UiPrimitive.Rectangle(rect, color, true, selectable: true), () => PickColor(value)));
    }

    private static void AddLabel(List<(UiPrimitive, Action?)> items, UiRect rect, string text)
    {
        items.Add((UiPrimitive.Label(rect, text, _statusStyle, Color.White, true), null));
    }

    // A button without an action is shown as disabled.
    private static void AddPickerButton(List<(UiPrimitive, Action?)> items, UiRect rect, string caption, Action? click)
    {
        var background = click == null ? new Color(40, 40, 45) : new Color(60, 60, 90);
        var text = click == null ? new Color(120, 120, 120) : caption == "Confirm" ? new Color(80, 230, 100) : Color.White;

        items.Add((UiPrimitive.Rectangle(rect, background, true, selectable: click != null), click));
        items.Add((UiPrimitive.Label(rect with { Y = rect.Y + 3 }, caption, _buttonStyle, text, true), null));
    }

    private bool IsOptionalColor(string name)
    {
        return name switch
        {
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

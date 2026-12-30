namespace SampSharp.Entities.SAMP.UI.Editor;

// Pages of previews of the sprites or models which match a search.
internal sealed partial class EditorSession
{
    private const int Columns = 6;
    private const int PageSize = Columns * 4;

    // The panel, the title, the cells, the marker and the buttons.
    private const int AssetTextDraws = 2 + PageSize * 2 + 4 + 10;

    private (string Value, string Name)[] _matches = [];
    private int _page;

    private void ShowAssetOptions((string Name, string? Value) property)
    {
        var list = new ListDialog(Caption(property.Name), "OK", "Back");
        list.Add("Search");
        list.Add("Custom value");

        ShowDialog(list, response =>
        {
            if (response.Response != DialogResponse.LeftButton)
            {
                return;
            }

            if (response.ItemIndex == 0)
            {
                ShowSearch(property);
            }
            else if (response.ItemIndex == 1)
            {
                ShowPropertyInput(property);
            }
        });
    }

    private void ShowSearch((string Name, string? Value) property)
    {
        var hint = property.Name == "sprite"
            ? "For example \"LD_CARD\" or \"radar\"."
            : "For example \"infernus\", \"vehicle\", \"weapon\", \"skin\" or \"41\".";

        var dialog = new InputDialog($"Search {Caption(property.Name)}", $"{hint}\nLeave empty to show all.", "Search", "Back");

        ShowDialog(dialog, response =>
        {
            if (response.Response != DialogResponse.LeftButton)
            {
                return;
            }

            var term = response.InputText?.Trim() ?? string.Empty;
            var catalog = property.Name == "sprite" ? SpriteCatalog.All : ModelCatalog.All;
            var matches = catalog.Where(x => x.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();

            if (matches.Length == 0)
            {
                var none = new MessageDialog("No results", $"Nothing matches \"{term}\".", "Search again", "Back");
                ShowDialog(none, again =>
                {
                    if (again.Response == DialogResponse.LeftButton)
                    {
                        ShowSearch(property);
                    }
                });
                return;
            }

            _matches = matches;
            _page = 0;
            _pickerProperty = property;
            _pickedColor = null;
            Mode = EditorMode.AssetPicker;
            Render();
            _player.SelectTextDraw(Hover);
        });
    }

    private List<(UiPrimitive, Action?)> BuildAssetPicker()
    {
        var items = new List<(UiPrimitive, Action?)>();
        var preview = _pickedColor == null ? _document.Preview : _document.PreviewWith(_selected, (_pickerProperty.Name, _pickedColor));
        items.AddRange(preview.Take(MaxTextDraws - AssetTextDraws).Select(x => (x with { Selectable = false }, (Action?)null)));

        var element = Element == null ? default : RectOf(Element);
        var left = element.X + element.Width / 2 < ScreenWidth / 2 ? 330f : 20f;
        const float top = 90;
        var pages = (_matches.Length + PageSize - 1) / PageSize;

        items.Add((UiPrimitive.Rectangle(new UiRect(left, top, 290, 240), new Color(20, 20, 30, 230), true), null));

        var name = _pickedColor == null ? _pickerProperty.Value ?? "none" : _matches.First(x => x.Value == _pickedColor).Name;
        AddLabel(items, new UiRect(left + 5, top + 6, 280, 9), $"{name} ({_page + 1}/{pages})");

        UiRect marked = default;

        for (var i = 0; i < PageSize; i++)
        {
            var rect = new UiRect(left + 11 + i % Columns * 45.5f, top + 22 + i / Columns * 47, 41, 43);
            var index = _page * PageSize + i;
            var value = index < _matches.Length ? _matches[index].Value : null;
            Action? click = value == null ? null : () => PickColor(value);

            marked = value != null && value == _pickedColor ? rect : marked;
            items.Add((UiPrimitive.Rectangle(rect, new Color(70, 70, 90), value != null), null));

            var cell = _pickerProperty.Name == "sprite"
                ? UiPrimitive.Sprite(rect, value, Color.White, value != null)
                : UiPrimitive.Preview(rect, value == null ? 0 : int.Parse(value, System.Globalization.CultureInfo.InvariantCulture),
                    new UiPreviewOptions { Background = new Color(70, 70, 90) }, Color.White, value != null);

            items.Add((cell with { Selectable = value != null }, click));
        }

        AddMarker(items, marked);

        const float buttons = top + 216;
        var property = _pickerProperty;

        AddPickerButton(items, new UiRect(left + 11, buttons, 50, 16), "Prev", pages > 1 ? () => TurnPage(-1, pages) : null);
        AddPickerButton(items, new UiRect(left + 65, buttons, 50, 16), "Next", pages > 1 ? () => TurnPage(1, pages) : null);
        AddPickerButton(items, new UiRect(left + 119, buttons, 50, 16), "Search", () => ShowSearch(property));
        AddPickerButton(items, new UiRect(left + 173, buttons, 50, 16), "Back", EnterCursor);
        AddPickerButton(items, new UiRect(left + 227, buttons, 52, 16), "Confirm", _pickedColor == null ? null : ConfirmColor);

        return items;
    }

    private void TurnPage(int direction, int pages)
    {
        _page = (_page + direction + pages) % pages;
        Render();
    }
}

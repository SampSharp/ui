namespace SampSharp.Entities.SAMP.UI.Editor;

// Pages of previews of the sprites or models which match a search.
internal sealed partial class EditorSession
{
    private const int Columns = 6;
    private const int PageSize = Columns * 4;

    private (string Value, string Name)[] _matches = [];
    private int _page;

    private void ShowAssetOptions((string Name, string? Value) property)
    {
        var list = new ListDialog(Caption(property.Name), "OK", "Back");
        list.Add("Search");
        list.Add("Custom value");

        ShowList(list, index =>
        {
            if (index == 0)
            {
                ShowSearch(property);
            }
            else
            {
                ShowPropertyInput(property);
            }
        });
    }

    private void ShowSearch((string Name, string? Value) property)
    {
        var hint = EditorDocument.KindOf(property.Name) == "sprite"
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
            var catalog = EditorDocument.KindOf(property.Name) == "sprite" ? SpriteCatalog.All : ModelCatalog.All;
            var matches = catalog.Where(x => x.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();

            if (matches.Length == 0)
            {
                Confirm("No results", $"Nothing matches \"{term}\".", "Search again", () => ShowSearch(property));
                return;
            }

            _matches = matches;
            _page = 0;
            _pickerProperty = property;
            _pickedColor = null;
            EnterPointerMode(EditorMode.AssetPicker);
        });
    }

    private (UiPrimitive[], UiContent) BuildAssetPicker()
    {
        var preview = _pickedColor == null ? _document.Preview : _document.PreviewWith(_selected, (_pickerProperty.Name, _pickedColor));
        var property = _pickerProperty;
        var pages = (_matches.Length + PageSize - 1) / PageSize;
        var name = _pickedColor == null ? property.Value ?? "none" : _matches.First(x => x.Value == _pickedColor).Name;
        UiRect marked = default;

        var cells = Enumerable.Range(0, PageSize).Select(i =>
        {
            var rect = new UiRect(11 + i % Columns * 45.5f, 22 + i / Columns * 47, 41, 43);
            var index = _page * PageSize + i;
            var value = index < _matches.Length ? _matches[index].Value : null;

            marked = value != null && value == _pickedColor ? rect : marked;
            return new CellModel(rect, value, EditorDocument.KindOf(property.Name) == "sprite", value == null ? null : () => PickColor(value));
        }).ToList();

        const float top = 216;
        ButtonModel[] buttons =
        [
            ButtonModel.Panel(new UiRect(11, top, 50, 16), "Prev", pages > 1 ? () => TurnPage(-1, pages) : null),
            ButtonModel.Panel(new UiRect(65, top, 50, 16), "Next", pages > 1 ? () => TurnPage(1, pages) : null),
            ButtonModel.Panel(new UiRect(119, top, 50, 16), "Search", () => ShowSearch(property)),
            ButtonModel.Panel(new UiRect(173, top, 50, 16), "Back", EnterCursor),
            ButtonModel.Panel(new UiRect(227, top, 52, 16), "Confirm", _pickedColor == null ? null : ConfirmColor)
        ];

        var model = new AssetPickerModel($"{name} ({_page + 1}/{pages})", cells, new MarkerModel(marked), buttons);

        return (preview, EditorViews.AssetPicker(model, PanelPosition(20, 330, 90)));
    }

    private void TurnPage(int direction, int pages)
    {
        _page = (_page + direction + pages) % pages;
        Render();
    }
}

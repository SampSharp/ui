using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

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

        var dialog = new InputDialog($"Search {Caption(property.Name)}", $"{Sentence(property.Name)}\n\n{hint}\nLeave empty to show all.", "Search", "Back");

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

        var cells = Enumerable.Range(0, PageSize).Select(i =>
        {
            var index = _page * PageSize + i;
            var value = index < _matches.Length ? _matches[index].Value : null;

            return new CellModel(value, EditorDocument.KindOf(property.Name) == "sprite", value != null && value == _pickedColor,
                value == null ? null : () => PickColor(value));
        }).ToList();

        var model = new AssetPickerModel($"{name} ({_page + 1}/{pages})", cells,
            ButtonModel.Panel("Prev", pages > 1 ? () => TurnPage(-1, pages) : null),
            ButtonModel.Panel("Next", pages > 1 ? () => TurnPage(1, pages) : null),
            ButtonModel.Panel("Search", () => ShowSearch(property)),
            ButtonModel.Panel("Back", EnterCursor),
            ButtonModel.Panel("Confirm", _pickedColor == null ? null : ConfirmColor));

        return (preview, EditorViews.AssetPicker(model, PanelPosition(20, 330, 90)));
    }

    private void TurnPage(int direction, int pages)
    {
        _page = (_page + direction + pages) % pages;
        Render();
    }
}

namespace SampSharp.Entities.SAMP.UI.Editor;

// What the editor draws: the preview, a clickable layer over each element, the outline of the selection and the toolbar.
internal sealed partial class EditorSession
{
    private static readonly UiTextStyle _buttonStyle = new() { Height = 9, Alignment = TextDrawAlignment.Center };
    private static readonly UiTextStyle _statusStyle = new() { Height = 8, Alignment = TextDrawAlignment.Center };

    private void Render()
    {
        _screen.Render(Mode switch
        {
            EditorMode.ColorPicker => BuildColorPicker(),
            EditorMode.AssetPicker => BuildAssetPicker(),
            EditorMode.Rotator => BuildRotator(),
            EditorMode.Mover => BuildMover(),
            _ => Build()
        });
    }

    private List<(UiPrimitive, Action?)> Build()
    {
        var items = new List<(UiPrimitive, Action?)>();

        AddPreview(items, _document.Preview);
        AddClickLayer(items);

        var selected = Element == null ? default : RectOf(Element);
        AddOutline(items, selected, Mode == EditorMode.Adjust ? Color.Red : Color.Yellow);
        AddToolbar(items, selected);
        return items;
    }

    // The client shows the key which the player has bound for each ~k~ name.
    private string KeyHelp()
    {
        const string move = "~k~~GO_FORWARD~ ~k~~GO_LEFT~ ~k~~GO_BACK~ ~k~~GO_RIGHT~";

        return $"{move}: move. {Modifier(Keys.Walk, "SNEAK_ABOUT", "resize")} {Modifier(Keys.Sprint, "PED_SPRINT", "faster")} " +
               $"{Modifier(Keys.Crouch, "PED_DUCK", "0.1")} ~k~~VEHICLE_ENTER_EXIT~: cursor";

        string Modifier(Keys key, string name, string effect)
        {
            var text = $"+~k~~{name}~: {effect}.";
            return (_held & key) != 0 ? $"~y~{text}~w~" : text;
        }
    }

    private void AddClickLayer(List<(UiPrimitive, Action?)> items)
    {
        var available = MaxTextDraws - ChromeTextDraws - items.Count;
        var regions = ClickRegions.Create([.. _document.Elements.Select(RectOf)]).Take(available).ToList();

        foreach (var (rect, index) in regions)
        {
            var color = new Color(255, 255, 255, index == _selected ? 40 : 10);
            items.Add((UiPrimitive.Rectangle(rect, color, true, selectable: true), () => Select(index)));
        }

        // Spare text draws, so that moving an element rarely changes their number, which would recreate all of them.
        var spare = Math.Min((regions.Count / 16 + 1) * 16, available) - regions.Count;

        for (var i = 0; i < spare; i++)
        {
            items.Add((UiPrimitive.Rectangle(default, default, false), null));
        }
    }

    private void AddToolbar(List<(UiPrimitive, Action?)> items, UiRect selected)
    {
        // Out of the way of the selected element.
        var top = selected.Y + selected.Height > 374 ? 8 : 384;

        items.Add((UiPrimitive.Rectangle(new UiRect(80, top, 480, 58), new Color(0, 0, 0, 200), true), null));

        // The upper row works on the elements, the lower one on the file.
        AddToolbarRow(items, top + 3,
        [
            new("Prev", () => Select(_selected - 1)),
            new("Next", () => Select(_selected + 1)),
            new("Edit", ShowProperties),
            new("Adjust", EnterMover),
            new("Add", ShowAdd),
            new("Delete", ShowDelete)
        ]);
        AddToolbarRow(items, top + 19,
        [
            new("Undo", Undo, _document.CanUndo),
            new("Redo", Redo, _document.CanRedo),
            new("Save", RequestSave),
            new("Close", RequestClose)
        ]);

        var status = Element == null
            ? "No elements, use Add"
            : FormattableString.Invariant(
                $"{_selected + 1}/{_document.Elements.Count} {Element.Type}: {selected.X} {selected.Y} {selected.Width} {selected.Height}");
        var help = Mode == EditorMode.Adjust
            ? KeyHelp()
            : "Click an element or a button. Esc: adjust with the keys";

        items.Add((UiPrimitive.Label(new UiRect(84, top + 36, 472, 8), _document.IsModified ? status + " (unsaved)" : status, _statusStyle,
            Color.White, true), null));
        items.Add((UiPrimitive.Label(new UiRect(84, top + 47, 472, 8), help, _statusStyle, Color.White, true), null));
    }

    private UiRect RectOf(UiDocumentElement element)
    {
        return _document.RectOf(element);
    }
}

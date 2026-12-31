using System.Numerics;

namespace SampSharp.Entities.SAMP.UI.Editor;

// What the editor shows in its modes. The layout is in EditorViews; here are the models of the views.
internal sealed partial class EditorSession
{
    private void Render()
    {
        var (preview, overlay) = Mode switch
        {
            EditorMode.ColorPicker => BuildColorPicker(),
            EditorMode.AssetPicker => BuildAssetPicker(),
            EditorMode.Rotator => BuildRotator(),
            EditorMode.Mover => BuildMover(),
            _ => BuildCursor()
        };

        _screen.Show(preview, overlay);
    }

    private (UiPrimitive[], UiContent) BuildCursor()
    {
        var preview = _document.Preview;
        var selected = Element == null ? default : BoundsOf(Element);

        var available = Math.Max(0, MaxTextDraws - EditorViews.ChromeTextDraws - preview.Length);
        var areas = ClickRegions.Create([.. _document.Elements.Select(BoundsOf)])
            .Take(available)
            .Select(x => new AreaModel(x.Rect, new Color(255, 255, 255, x.Index == _selected ? 40 : 10), () => Select(x.Index)))
            .ToList();

        // Spare text draws, so that moving an element rarely changes their number, which would recreate all of them.
        var capacity = Math.Min((areas.Count / 16 + 1) * 16, available);

        var outline = new OutlineModel(selected, Mode == EditorMode.Adjust ? Color.Red : Color.Yellow, Element != null);

        // Out of the way of the selected element.
        var top = selected.Y + selected.Height > 374 ? 8 : 384;

        return (preview, UiContent.Of(EditorViews.Cursor(capacity), new CursorModel(areas, outline, CellOutline(), Toolbar(Element == null ? default : _document.RectOf(Element)), top)));
    }

    private ToolbarModel Toolbar(UiRect selected)
    {
        // The upper row works on the elements, the lower one on the file.
        ButtonModel[] buttons =
        [
            .. ToolbarRow(3,
                ("Prev", () => Select(_selected - 1)),
                ("Next", () => Select(_selected + 1)),
                ("Edit", ShowProperties),
                ("Adjust", EnterMover),
                ("Add", ShowAdd),
                ("Copy", Duplicate),
                ("Delete", ShowDelete)),
            .. ToolbarRow(19,
                ("Undo", _document.CanUndo ? Undo : null),
                ("Redo", _document.CanRedo ? Redo : null),
                ("Save", RequestSave),
                _document.Scope.Component == null ? ("Close", RequestClose) : ("Back", LeaveComponent))
        ];

        var status = Element == null
            ? "No elements, use Add"
            : FormattableString.Invariant(
                $"{_selected + 1}/{_document.Elements.Count} {Element.Type}: {selected.X} {selected.Y} {selected.Width} {selected.Height}");
        var help = Mode == EditorMode.Adjust
            ? KeyHelp()
            : "Click an element or a button. Esc: adjust with the keys";

        if (_document.Scope.Component is { } component)
        {
            status = $"{component}: {status}";
        }

        return new ToolbarModel(buttons, _document.IsModified ? status + " (unsaved)" : status, help);
    }

    // Buttons in the middle of the toolbar.
    private static IEnumerable<ButtonModel> ToolbarRow(float y, params (string Caption, Action? Click)[] buttons)
    {
        const float spacing = 67;
        var left = 240 - buttons.Length * spacing / 2 + 1.5f;

        return buttons.Select((x, i) => ButtonModel.Toolbar(new UiRect(left + i * spacing, y, 64, 13), x.Caption, x.Click));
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

    // The position of a panel, on the other side of the screen than the selected element.
    private Vector2 PanelPosition(float left, float right, float top)
    {
        var element = Element == null ? default : BoundsOf(Element);
        return new Vector2(element.X + element.Width / 2 < ScreenWidth / 2 ? right : left, top);
    }

    private UiRect BoundsOf(UiDocumentElement element)
    {
        return _document.BoundsOf(element);
    }

    // The first item of a selected list, which is what its position and size are about, or the component being edited.
    private OutlineModel CellOutline()
    {
        var cell = Element?.Type == "repeat" ? _document.RectOf(Element) : _document.Scope.Cell;
        return new OutlineModel(cell, new Color(255, 255, 255, 160), cell != default);
    }
}

using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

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

        var available = Math.Max(0, MaxTextDraws - EditorViews.ChromeTextDraws - preview.Count(x => x.Visible));
        var areas = ClickRegions.Create([.. _document.Elements.Select(BoundsOf)])
            .Take(available)
            .Select(x => new AreaModel(x.Rect, Highlight(x.Index == _selected), () => Select(x.Index)))
            .ToList();

        // Spare text draws, so that moving an element rarely changes their number, which would recreate all of them.
        var capacity = Math.Min((areas.Count / 16 + 1) * 16, available);

        var outline = new OutlineModel(selected, Mode == EditorMode.Adjust ? Color.Red : Color.Yellow, Element != null);

        // Out of the way of the selected element.
        var top = selected.Y + selected.Height > 374 ? 8 : 384;

        return (preview, UiContent.Of(EditorViews.Cursor(capacity), new CursorModel(areas, outline, CellOutline(), Toolbar(Element == null ? default : _document.RectOf(Element)), top)));
    }

    // Only while choosing an element: otherwise it changes how the view looks.
    private Color Highlight(bool selected)
    {
        var alpha = Mode != EditorMode.Cursor ? 0 : selected ? 40 : 10;
        return new Color(255, 255, 255, alpha);
    }

    private ToolbarModel Toolbar(UiRect selected)
    {
        var count = _document.Elements.Count;
        var selection = Element == null ? "No elements" : $"{Element.Type} {_selected + 1}/{count}";

        var view = _file.Name;
        if (_document.Scope.Component is { } component)
        {
            view = $"{view}: {component}";
        }

        if (_document.IsModified)
        {
            view += " (changed)";
        }

        if (_file.Write == null)
        {
            view += " (read-only)";
        }

        if (Element != null)
        {
            view += FormattableString.Invariant($"    {selected.X} {selected.Y} {selected.Width} {selected.Height}");
        }

        var help = Mode == EditorMode.Adjust
            ? KeyHelp()
            : "Click an element or a button. Esc: adjust with the keys. F7: show or hide the chat";

        return new ToolbarModel(
            ButtonModel.Toolbar("<", () => Select(_selected - 1)),
            ButtonModel.Toolbar(">", () => Select(_selected + 1)),
            selection,
            [
                ButtonModel.Toolbar("Edit", ShowProperties),
                ButtonModel.Toolbar("Adjust", EnterMover),
                ButtonModel.Toolbar("Add", ShowAdd),
                ButtonModel.Toolbar("Copy", Duplicate)
            ],
            ButtonModel.Toolbar("Delete", ShowDelete, new Color(110, 30, 30)),
            [
                ButtonModel.Toolbar("Undo", _document.CanUndo ? Undo : null),
                ButtonModel.Toolbar("Redo", _document.CanRedo ? Redo : null)
            ],
            view,
            [
                SaveButton(),
                _document.Scope.Component == null
                    ? ButtonModel.Toolbar("Close", RequestClose)
                    : ButtonModel.Toolbar("Back", LeaveComponent)
            ],
            help);
    }

    // Green while there is something to save.
    private ButtonModel SaveButton()
    {
        if (_file.Write == null)
        {
            return ButtonModel.Panel("Save", null);
        }

        return _document.IsModified
            ? ButtonModel.Toolbar("Save", RequestSave, new Color(30, 110, 40))
            : ButtonModel.Panel("Save", null) with { Click = RequestSave };
    }

    // The client shows the key which the player has bound for each ~k~ name.
    private string KeyHelp()
    {
        const string move = "~k~~GO_FORWARD~ ~k~~GO_LEFT~ ~k~~GO_BACK~ ~k~~GO_RIGHT~";

        return $"{move}: move. {Modifier(Keys.Walk, "SNEAK_ABOUT", "resize")} {Modifier(Keys.Sprint, "PED_SPRINT", "faster")} " +
               $"{Modifier(Keys.Crouch, "PED_DUCK", "0.1")} " +
               (HasLetters ? $"{Modifier(Keys.Jump, "PED_JUMPING", "letters")} " : string.Empty) +
               "~k~~VEHICLE_ENTER_EXIT~: cursor. F7: chat";

        string Modifier(Keys key, string name, string effect)
        {
            var text = $"+~k~~{name}~: {effect}.";
            return (_held & key) != 0 ? $"~y~{text}~s~" : text;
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

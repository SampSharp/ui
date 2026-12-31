using System.Numerics;

namespace SampSharp.Entities.SAMP.UI.Editor;

internal sealed record ButtonModel(UiRect Rect, string Caption, Action? Click, Color Background, Color CaptionColor)
{
    // For view files, which call methods.
    public bool Enabled => Click != null;

    public void Press()
    {
        Click?.Invoke();
    }

    // A button of the toolbar without an action has a gray caption.
    public static ButtonModel Toolbar(UiRect rect, string caption, Action? click)
    {
        return new ButtonModel(rect, caption, click, new Color(60, 60, 90), click == null ? Color.Gray : Color.White);
    }

    // A button of a panel without an action is shown as disabled.
    public static ButtonModel Panel(UiRect rect, string caption, Action? click)
    {
        var background = click == null ? new Color(40, 40, 45) : new Color(60, 60, 90);
        var text = click == null ? new Color(120, 120, 120) : caption == "Confirm" ? new Color(80, 230, 100) : Color.White;

        return new ButtonModel(rect, caption, click, background, text);
    }
}

// A rectangle which can be clicked: an area of an element.
internal sealed record AreaModel(UiRect Rect, Color Color, Action? Click);

// A color which can be picked, marked if it is the picked one.
internal sealed record SwatchModel(Color Color, bool Marked, Action? Click)
{
    public bool Enabled => Click != null;

    public void Press()
    {
        Click?.Invoke();
    }
}

internal sealed record OutlineModel(UiRect Rect, Color Color, bool Visible);

// The markers around a picked cell; hidden without one.
internal sealed record MarkerModel(UiRect Cell);

internal sealed record ToolbarModel(IReadOnlyList<ButtonModel> Buttons, string Status, string Help);

internal sealed record CursorModel(
    IReadOnlyList<AreaModel> Areas,
    OutlineModel Selection,
    OutlineModel Cell,
    ToolbarModel Toolbar,
    float ToolbarTop);

internal sealed record ColorPickerModel(
    string Title,
    Color Previous,
    bool ShowPrevious,
    IReadOnlyList<SwatchModel> Palette,
    IReadOnlyList<SwatchModel> Recent,
    IReadOnlyList<ButtonModel> Buttons);

internal sealed record CellModel(UiRect Rect, string? Value, bool IsSprite, Action? Click);

internal sealed record AssetPickerModel(string Title, IReadOnlyList<CellModel> Cells, MarkerModel Marker, IReadOnlyList<ButtonModel> Buttons);

internal sealed record RotatorRowModel(string Label, Action Less, Action More);

internal sealed record RotatorModel(IReadOnlyList<RotatorRowModel> Rows, IReadOnlyList<ButtonModel> Buttons);

internal sealed record MoverPanelModel(string Values, string Title, IReadOnlyList<ButtonModel> Buttons);

internal sealed record MoverModel(OutlineModel Selection, OutlineModel Cell, MoverPanelModel Panel, Vector2 PanelPosition);

internal sealed record PanelModel<T>(T Content, Vector2 Position) where T : class;

// The views of the editor. Panels and their parts use coordinates relative to their own origin.
internal static class EditorViews
{
    private static readonly UiTextStyle _buttonStyle = new() { Height = 9, Alignment = TextDrawAlignment.Center };
    private static readonly UiTextStyle _textStyle = new() { Height = 8, Alignment = TextDrawAlignment.Center };

    private static Color PanelColor => new(20, 20, 30, 230);

    private static readonly UiView<ButtonModel> _button = UiView.Create<ButtonModel>(ui => ui
        .Button(ui.Bind(x => x.Rect), ui.Bind(x => x.Caption), x => x.Model.Click!(), ui.Bind(x => x.Background), _buttonStyle,
            captionColor: ui.Bind(x => x.CaptionColor), enabled: x => x.Click != null));

    private static readonly UiView<AreaModel> _area = UiView.Create<AreaModel>(ui => ui
        .Panel(ui.Bind(x => x.Rect), ui.Bind(x => x.Color), click: x => x.Model.Click!(), enabled: x => x.Click != null));

    private static readonly UiView<OutlineModel> _outline = UiView.Create<OutlineModel>(ui => ui
        .Panel(ui.Bind(x => x.Rect with { Height = 1 }), ui.Bind(x => x.Color), x => x.Visible)
        .Panel(ui.Bind(x => x.Rect with { Y = x.Rect.Y + x.Rect.Height - 1, Height = 1 }), ui.Bind(x => x.Color), x => x.Visible)
        .Panel(ui.Bind(x => x.Rect with { Width = 1 }), ui.Bind(x => x.Color), x => x.Visible)
        .Panel(ui.Bind(x => x.Rect with { X = x.Rect.X + x.Rect.Width - 1, Width = 1 }), ui.Bind(x => x.Color), x => x.Visible));

    private static readonly UiView<MarkerModel> _marker = UiView.Create<MarkerModel>(ui => ui
        .Panel(ui.Bind(x => x.Cell with { Y = x.Cell.Y - 2, Height = 2 }), Color.White, x => x.Cell != default)
        .Panel(ui.Bind(x => x.Cell with { Y = x.Cell.Y + x.Cell.Height, Height = 2 }), Color.White, x => x.Cell != default)
        .Panel(ui.Bind(x => x.Cell with { X = x.Cell.X - 2, Width = 2 }), Color.White, x => x.Cell != default)
        .Panel(ui.Bind(x => x.Cell with { X = x.Cell.X + x.Cell.Width, Width = 2 }), Color.White, x => x.Cell != default));

    private static readonly UiView<ToolbarModel> _toolbar = UiView.Create<ToolbarModel>(ui => ui
        .Panel(new UiRect(0, 0, 480, 58), new Color(0, 0, 0, 200))
        .Repeat(11, _button, x => x.Buttons)
        .Text(new UiRect(4, 36, 472, 8), ui.Bind(x => x.Status), _textStyle)
        .Text(new UiRect(4, 47, 472, 8), ui.Bind(x => x.Help), _textStyle));

    private static readonly UiView<PanelModel<ColorPickerModel>> _colorPicker = Positioned(Load<ColorPickerModel>("colorpicker"));

    private static readonly UiView<CellModel> _spriteCell = UiView.Create<CellModel>(ui => ui
        .Sprite(ui.Bind(x => x.Rect), ui.Bind(x => x.Value!), click: x => x.Model.Click!(), enabled: x => x.Click != null));

    private static readonly UiView<CellModel> _modelCell = UiView.Create<CellModel>(ui => ui
        .PreviewModel(ui.Bind(x => x.Rect), ui.Bind(x => int.Parse(x.Value!, System.Globalization.CultureInfo.InvariantCulture)),
            new UiPreviewOptions { Background = new Color(70, 70, 90) }, click: x => x.Model.Click!(), enabled: x => x.Click != null));

    private static readonly UiView<CellModel> _cell = UiView.Create<CellModel>(ui => ui
        .Panel(ui.Bind(x => x.Rect), new Color(70, 70, 90), x => x.Value != null)
        .Slot(1, x => x.Value == null ? default : UiContent.Of(x.IsSprite ? _spriteCell : _modelCell, x)));

    private static readonly UiView<PanelModel<AssetPickerModel>> _assetPicker = Positioned(UiView.Create<AssetPickerModel>(ui => ui
        .Panel(new UiRect(0, 0, 290, 240), PanelColor)
        .Text(new UiRect(5, 6, 280, 9), ui.Bind(x => x.Title), _textStyle)
        .Repeat(24, _cell, x => x.Cells)
        .Include(_marker, x => x.Marker)
        .Repeat(5, _button, x => x.Buttons)));

    private static readonly UiView<RotatorRowModel> _rotatorRow = UiView.Create<RotatorRowModel>(ui => ui
        .Text(new UiRect(10, 4, 90, 9), ui.Bind(x => x.Label), _textStyle)
        .Include(_button, x => ButtonModel.Panel(new UiRect(110, 0, 45, 16), "-", x.Less))
        .Include(_button, x => ButtonModel.Panel(new UiRect(165, 0, 45, 16), "+", x.More)));

    private static readonly UiView<PanelModel<RotatorModel>> _rotator = Positioned(UiView.Create<RotatorModel>(ui => ui
        .Panel(new UiRect(0, 0, 220, 150), PanelColor)
        .Text(new UiRect(5, 6, 210, 9), "Rotation and zoom", _textStyle)
        .Repeat(4, _rotatorRow, x => x.Rows, i => new Vector2(0, 22 + i * 21))
        .Repeat(4, _button, x => x.Buttons)));

    private static readonly UiView<MoverPanelModel> _moverPanel = UiView.Create<MoverPanelModel>(ui => ui
        .Panel(new UiRect(0, 0, 220, 140), PanelColor)
        .Text(new UiRect(5, 5, 210, 9), ui.Bind(x => x.Values), _textStyle)
        .Text(new UiRect(5, 17, 210, 8), ui.Bind(x => x.Title), _textStyle)
        .Repeat(8, _button, x => x.Buttons));

    private static readonly Dictionary<int, UiView<CursorModel>> _cursors = [];

    public static UiView<MoverModel> Mover { get; } = UiView.Create<MoverModel>(ui => ui
        .Include(_outline, x => x.Cell)
        .Include(_outline, x => x.Selection)
        .Include(_moverPanel, x => x.Panel, ui.Bind(x => x.PanelPosition)));

    // The text draws of the toolbar and the outline of the selection, next to those of the areas which can be clicked.
    public static int ChromeTextDraws => Cursor(0).PrimitiveCount;

    public static UiView<CursorModel> Cursor(int areas)
    {
        // The editor runs on the thread of the server.
        if (!_cursors.TryGetValue(areas, out var view))
        {
            view = UiView.Create<CursorModel>(ui => ui
                .Repeat(areas, _area, x => x.Areas)
                .Include(_outline, x => x.Cell)
                .Include(_outline, x => x.Selection)
                .Include(_toolbar, x => x.Toolbar, ui.Bind(x => new Vector2(80, x.ToolbarTop))));
            _cursors[areas] = view;
        }

        return view;
    }

    public static UiContent ColorPicker(ColorPickerModel model, Vector2 position)
    {
        return UiContent.Of(_colorPicker, new PanelModel<ColorPickerModel>(model, position));
    }

    public static UiContent AssetPicker(AssetPickerModel model, Vector2 position)
    {
        return UiContent.Of(_assetPicker, new PanelModel<AssetPickerModel>(model, position));
    }

    public static UiContent Rotator(RotatorModel model, Vector2 position)
    {
        return UiContent.Of(_rotator, new PanelModel<RotatorModel>(model, position));
    }

    // A view file which is part of the editor.
    private static UiView<T> Load<T>(string name) where T : class
    {
        using var stream = typeof(EditorViews).Assembly.GetManifestResourceStream($"{name}.ui.json")!;
        using var reader = new StreamReader(stream);

        return UiView.Parse<T>(reader.ReadToEnd());
    }

    private static UiView<PanelModel<T>> Positioned<T>(UiView<T> panel) where T : class
    {
        return UiView.Create<PanelModel<T>>(ui => ui.Include(panel, x => x.Content, ui.Bind(x => x.Position)));
    }
}

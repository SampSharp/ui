using System.Numerics;

namespace SampSharp.Entities.SAMP.UI.Editor;

internal sealed record ButtonModel(string Caption, Action? Click, Color Background, Color CaptionColor)
{
    // A button of the toolbar without an action has a gray caption.
    public static ButtonModel Toolbar(string caption, Action? click)
    {
        return new ButtonModel(caption, click, new Color(60, 60, 90), click == null ? Color.Gray : Color.White);
    }

    // A button of a panel without an action is shown as disabled.
    public static ButtonModel Panel(string caption, Action? click)
    {
        var background = click == null ? new Color(40, 40, 45) : new Color(60, 60, 90);
        var text = click == null ? new Color(120, 120, 120) : caption == "Confirm" ? new Color(80, 230, 100) : Color.White;

        return new ButtonModel(caption, click, background, text);
    }
}

// A rectangle which can be clicked: an area of an element.
internal sealed record AreaModel(UiRect Rect, Color Color, Action? Click);

// A color which can be picked, marked if it is the picked one.
internal sealed record SwatchModel(Color Color, bool Marked, Action? Click);

internal sealed record OutlineModel(UiRect Rect, Color Color, bool Visible);

// The upper row of buttons works on the elements, the lower one on the file.
internal sealed record ToolbarModel(IReadOnlyList<ButtonModel> Elements, IReadOnlyList<ButtonModel> File, string Status, string Help);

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

// A sprite or model which can be picked; an empty cell without a value.
internal sealed record CellModel(string? Value, bool IsSprite, bool Marked, Action? Click)
{
    public bool HasValue => Value != null;

    public bool ShowSprite => HasValue && IsSprite;

    public bool ShowModel => HasValue && !IsSprite;

    public string Sprite => ShowSprite ? Value! : string.Empty;

    public int Model => ShowModel ? int.Parse(Value!, System.Globalization.CultureInfo.InvariantCulture) : 0;
}

internal sealed record AssetPickerModel(
    string Title,
    IReadOnlyList<CellModel> Cells,
    ButtonModel Previous,
    ButtonModel Next,
    ButtonModel Search,
    ButtonModel Back,
    ButtonModel Confirm);

internal sealed record RotatorRowModel(string Label, Action Less, Action More);

internal sealed record RotatorModel(
    IReadOnlyList<RotatorRowModel> Rows,
    ButtonModel Step,
    ButtonModel Custom,
    ButtonModel Back,
    ButtonModel Confirm);

internal sealed record MoverPanelModel(
    string Values,
    string Title,
    ButtonModel Up,
    ButtonModel Down,
    ButtonModel Left,
    ButtonModel Right,
    ButtonModel Mode,
    ButtonModel Keys,
    ButtonModel Step,
    ButtonModel Done);

internal sealed record MoverModel(OutlineModel Selection, OutlineModel Cell, MoverPanelModel Panel, Vector2 PanelPosition);

internal sealed record PanelModel<T>(T Content, Vector2 Position) where T : class;

// The views of the editor: the panels and the toolbar are the view files in Views, the parts which change in number are code.
// Panels and their parts use coordinates relative to their own origin.
internal static class EditorViews
{
    private static readonly UiView<AreaModel> _area = UiView.Create<AreaModel>(ui => ui
        .Panel(ui.Bind(x => x.Rect), ui.Bind(x => x.Color), click: x => x.Model.Click!(), enabled: x => x.Click != null));

    private static readonly UiView<OutlineModel> _outline = UiView.Create<OutlineModel>(ui => ui
        .Panel(ui.Bind(x => x.Rect with { Height = 1 }), ui.Bind(x => x.Color), x => x.Visible)
        .Panel(ui.Bind(x => x.Rect with { Y = x.Rect.Y + x.Rect.Height - 1, Height = 1 }), ui.Bind(x => x.Color), x => x.Visible)
        .Panel(ui.Bind(x => x.Rect with { Width = 1 }), ui.Bind(x => x.Color), x => x.Visible)
        .Panel(ui.Bind(x => x.Rect with { X = x.Rect.X + x.Rect.Width - 1, Width = 1 }), ui.Bind(x => x.Color), x => x.Visible));

    private static readonly UiView<ToolbarModel> _toolbar = Load<ToolbarModel>("toolbar");
    private static readonly UiView<PanelModel<ColorPickerModel>> _colorPicker = Positioned(Load<ColorPickerModel>("colorpicker"));
    private static readonly UiView<PanelModel<AssetPickerModel>> _assetPicker = Positioned(Load<AssetPickerModel>("assetpicker"));
    private static readonly UiView<PanelModel<RotatorModel>> _rotator = Positioned(Load<RotatorModel>("rotator"));
    private static readonly UiView<MoverPanelModel> _moverPanel = Load<MoverPanelModel>("mover");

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

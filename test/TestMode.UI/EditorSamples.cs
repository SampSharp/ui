using SampSharp.Entities.SAMP;
using SampSharp.Entities.Extensions.UI.Editor;

namespace TestMode.UI;

// Models with which the view files of the editor can be edited. The editor tests use them as well.
internal static class EditorSamples
{
    public static readonly string[] Views = ["colorpicker", "assetpicker", "rotator", "mover", "toolbar"];

    public static void Open(IUiEditorService editor, Player player, string path, string view)
    {
        switch (view)
        {
            case "colorpicker":
                editor.Open(player, path, ColorPicker());
                break;
            case "assetpicker":
                editor.Open(player, path, AssetPicker());
                break;
            case "rotator":
                editor.Open(player, path, Rotator());
                break;
            case "mover":
                editor.Open(player, path, Mover());
                break;
            default:
                editor.Open(player, path, Toolbar());
                break;
        }
    }

    private static ColorPickerModel ColorPicker()
    {
        Color[] colors = [Color.Red, Color.Green, Color.Blue, Color.Yellow, Color.White, Color.Gray];
        var palette = Enumerable.Range(0, 32).Select(i => new SwatchModel(colors[i % colors.Length], i == 1, () => { })).ToList();
        var recent = Enumerable.Range(0, 8).Select(i => new SwatchModel(colors[i % colors.Length], false, () => { })).ToList();
        var buttons = new[] { "Confirm", "Custom", "Back", "None" }.Select(Button).ToList();

        return new ColorPickerModel("text color: #FFFFFF", Color.White, true, palette, recent, buttons);
    }

    private static AssetPickerModel AssetPicker()
    {
        var cells = Enumerable.Range(0, 24)
            .Select(i => new CellModel(i < 20 ? "LD_BEAT:chit" : null, true, i == 1, () => { }))
            .ToList();

        return new AssetPickerModel("LD_BEAT:chit (1/3)", cells, Button("Prev"), Button("Next"), Button("Search"), Button("Back"),
            Button("Confirm"));
    }

    private static RotatorModel Rotator()
    {
        var rows = new[] { "X: 0", "Y: 0", "Z: 0", "zoom: 1" }.Select(x => new RotatorRowModel(x, () => { }, () => { })).ToList();

        return new RotatorModel(rows, Button("Step: 15"), Button("Custom"), Button("Back"), Button("Confirm"));
    }

    private static MoverPanelModel Mover()
    {
        return new MoverPanelModel("100 100 50 50", "Position", Button("Up"), Button("Down"), Button("Left"), Button("Right"),
            Button("Move"), Button("Keys"), Button("Step: 1"), Button("Done"));
    }

    private static ToolbarModel Toolbar()
    {
        return new ToolbarModel(ToolbarButton("<"), ToolbarButton(">"), "panel 1/3",
            [.. new[] { "Edit", "Adjust", "Add", "Copy" }.Select(ToolbarButton)],
            ToolbarButton("Delete"),
            [ToolbarButton("Undo"), ToolbarButton("Redo")],
            "hud    100 100 50 50",
            [ToolbarButton("Save"), ToolbarButton("Close")],
            "Click an element or a button. Esc: adjust with the keys");
    }

    private static ButtonModel Button(string caption)
    {
        return ButtonModel.Panel(caption, () => { });
    }

    private static ButtonModel ToolbarButton(string caption)
    {
        return ButtonModel.Toolbar(caption, () => { });
    }
}

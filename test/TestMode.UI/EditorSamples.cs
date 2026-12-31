using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.UI;
using SampSharp.Entities.SAMP.UI.Editor;

namespace TestMode.UI;

// Models with which the view files of the editor can be edited.
internal static class EditorSamples
{
    public static ColorPickerModel ColorPicker()
    {
        Color[] colors = [Color.Red, Color.Green, Color.Blue, Color.Yellow, Color.White, Color.Gray];
        var palette = Enumerable.Range(0, 32).Select(i => new SwatchModel(colors[i % colors.Length], i == 1, () => { })).ToList();
        var recent = Enumerable.Range(0, 8).Select(i => new SwatchModel(colors[i % colors.Length], false, () => { })).ToList();
        string[] captions = ["Confirm", "Custom", "Back", "None"];

        // The buttons are placed by the view, so their rectangle is not used.
        var buttons = captions.Select(x => ButtonModel.Panel(default, x, () => { })).ToList();

        return new ColorPickerModel("text color: #FFFFFF", Color.White, true, palette, recent, buttons);
    }
}

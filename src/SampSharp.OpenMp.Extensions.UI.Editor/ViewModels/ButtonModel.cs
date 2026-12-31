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

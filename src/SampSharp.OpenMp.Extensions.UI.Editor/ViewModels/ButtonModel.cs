using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

internal sealed record ButtonModel(string Caption, Action? Click, Color Background, Color CaptionColor)
{
    // A button of the toolbar without an action is darker, with a gray caption.
    public static ButtonModel Toolbar(string caption, Action? click, Color? background = null)
    {
        return click == null
            ? Panel(caption, null)
            : new ButtonModel(caption, click, background ?? new Color(60, 60, 90), Color.White);
    }

    // A button of a panel without an action is shown as disabled.
    public static ButtonModel Panel(string caption, Action? click)
    {
        var background = click == null ? new Color(40, 40, 45) : new Color(60, 60, 90);
        var text = click == null ? new Color(120, 120, 120) : caption == "Confirm" ? new Color(80, 230, 100) : Color.White;

        return new ButtonModel(caption, click, background, text);
    }
}

namespace SampSharp.Entities.SAMP.UI.Editor;

// The parts which the toolbar and the panels are made of.
internal sealed partial class EditorSession
{
    // The edited view below everything else. Its buttons must not react to clicks, and it gives up text draws to a panel.
    private static void AddPreview(List<(UiPrimitive, Action?)> items, UiPrimitive[] preview, int reserved = 0)
    {
        items.AddRange(preview.Take(MaxTextDraws - reserved).Select(x => (x with { Selectable = false }, (Action?)null)));
    }

    private static void AddPanel(List<(UiPrimitive, Action?)> items, UiRect rect)
    {
        items.Add((UiPrimitive.Rectangle(rect, new Color(20, 20, 30, 230), true), null));
    }

    // The horizontal position of a panel, on the other side of the screen than the selected element.
    private float PanelLeft(float left, float right)
    {
        var element = Element == null ? default : RectOf(Element);
        return element.X + element.Width / 2 < ScreenWidth / 2 ? right : left;
    }

    // The outline of the picked cell, always there so that the number of text draws does not change.
    private static void AddMarker(List<(UiPrimitive, Action?)> items, UiRect marked)
    {
        var visible = marked != default;
        items.Add((UiPrimitive.Rectangle(marked with { Y = marked.Y - 2, Height = 2 }, Color.White, visible), null));
        items.Add((UiPrimitive.Rectangle(marked with { Y = marked.Y + marked.Height, Height = 2 }, Color.White, visible), null));
        items.Add((UiPrimitive.Rectangle(marked with { X = marked.X - 2, Width = 2 }, Color.White, visible), null));
        items.Add((UiPrimitive.Rectangle(marked with { X = marked.X + marked.Width, Width = 2 }, Color.White, visible), null));
    }

    private static void AddLabel(List<(UiPrimitive, Action?)> items, UiRect rect, string text)
    {
        items.Add((UiPrimitive.Label(rect, text, _statusStyle, Color.White, true), null));
    }

    // A button without an action is shown as disabled.
    private static void AddPickerButton(List<(UiPrimitive, Action?)> items, UiRect rect, string caption, Action? click)
    {
        var background = click == null ? new Color(40, 40, 45) : new Color(60, 60, 90);
        var text = click == null ? new Color(120, 120, 120) : caption == "Confirm" ? new Color(80, 230, 100) : Color.White;

        items.Add((UiPrimitive.Rectangle(rect, background, true, selectable: click != null), click));
        items.Add((UiPrimitive.Label(rect with { Y = rect.Y + 3 }, caption, _buttonStyle, text, true), null));
    }

    private void AddOutline(List<(UiPrimitive, Action?)> items, UiRect selected, Color color)
    {
        items.Add((UiPrimitive.Rectangle(selected with { Height = 1 }, color, Element != null), null));
        items.Add((UiPrimitive.Rectangle(selected with { Y = selected.Y + selected.Height - 1, Height = 1 }, color, Element != null), null));
        items.Add((UiPrimitive.Rectangle(selected with { Width = 1 }, color, Element != null), null));
        items.Add((UiPrimitive.Rectangle(selected with { X = selected.X + selected.Width - 1, Width = 1 }, color, Element != null), null));
    }

    // A row of buttons in the middle of the toolbar.
    private static void AddToolbarRow(List<(UiPrimitive, Action?)> items, float y, ToolbarButton[] buttons)
    {
        const float spacing = 79;
        var left = 320 - buttons.Length * spacing / 2 + 2;

        for (var i = 0; i < buttons.Length; i++)
        {
            var (caption, click, enabled) = buttons[i];
            var rect = new UiRect(left + i * spacing, y, 75, 13);

            items.Add((UiPrimitive.Rectangle(rect, new Color(60, 60, 90), true, selectable: true), click));
            items.Add((UiPrimitive.Label(rect with { Y = rect.Y + 2 }, caption, _buttonStyle, enabled ? Color.White : Color.Gray, true),
                null));
        }
    }

    // A button which is not enabled has a gray caption; clicking it does nothing.
    private sealed record ToolbarButton(string Caption, Action Click, bool Enabled = true);
}

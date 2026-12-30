namespace SampSharp.Entities.SAMP.UI.Editor;

// A cross of buttons which moves or resizes the selected element.
internal sealed partial class EditorSession
{
    private static readonly float[] _moveSteps = [1, 10, 0.1f];

    private bool _resizing;
    private int _moveStep;
    private float _moverLeft;

    private void EnterMover()
    {
        if (Element == null)
        {
            return;
        }

        var element = RectOf(Element);
        _moverLeft = element.X + element.Width / 2 < ScreenWidth / 2 ? 390 : 30;
        _resizing = false;
        Mode = EditorMode.Mover;
        Render();
    }

    private List<(UiPrimitive, Action?)> BuildMover()
    {
        var items = new List<(UiPrimitive, Action?)>();
        items.AddRange(_document.Preview.Select(x => (x with { Selectable = false }, (Action?)null)));
        var selected = Element == null ? default : RectOf(Element);
        AddOutline(items, selected, Color.Red);

        const float top = 140;

        // The panel moves to the other side when the element gets under it, unless that side covers as much of it.
        var other = _moverLeft < ScreenWidth / 2 ? 390 : 30;
        if (Covered(other) < Covered(_moverLeft))
        {
            _moverLeft = other;
        }
        var center = _moverLeft + 110;
        const float middle = top + 68;
        var step = _moveSteps[_moveStep];

        items.Add((UiPrimitive.Rectangle(new UiRect(_moverLeft, top, 220, 140), new Color(20, 20, 30, 230), true), null));
        AddLabel(items, new UiRect(_moverLeft + 5, top + 5, 210, 9), Element?.Rect == null ? string.Empty : string.Join(' ', Element.Rect));
        AddLabel(items, new UiRect(_moverLeft + 5, top + 17, 210, 8), _resizing ? "Size: left/right width, up/down height" : "Position");

        AddMoveButton(items, new UiRect(center - 25, middle - 30, 50, 18), "Up", 0, -step);
        AddMoveButton(items, new UiRect(center - 25, middle + 18, 50, 18), "Down", 0, step);
        AddMoveButton(items, new UiRect(center - 82, middle - 6, 50, 18), "Left", -step, 0);
        AddMoveButton(items, new UiRect(center + 32, middle - 6, 50, 18), "Right", step, 0);
        AddPickerButton(items, new UiRect(center - 25, middle - 6, 50, 18), _resizing ? "Size" : "Move", () =>
        {
            _resizing = !_resizing;
            Render();
        });

        AddPickerButton(items, new UiRect(_moverLeft + 8, top + 116, 60, 16), "Keys", EnterAdjust);
        AddPickerButton(items, new UiRect(_moverLeft + 74, top + 116, 72, 16), FormattableString.Invariant($"Step: {step}"), () =>
        {
            _moveStep = (_moveStep + 1) % _moveSteps.Length;
            Render();
        });
        AddPickerButton(items, new UiRect(_moverLeft + 152, top + 116, 60, 16), "Done", EnterCursor);

        return items;

        float Covered(float left)
        {
            var width = Math.Min(left + 220, selected.X + selected.Width) - Math.Max(left, selected.X);
            var height = Math.Min(top + 140, selected.Y + selected.Height) - Math.Max(top, selected.Y);
            return Math.Max(0, width) * Math.Max(0, height);
        }
    }

    private void AddMoveButton(List<(UiPrimitive, Action?)> items, UiRect rect, string caption, float x, float y)
    {
        AddPickerButton(items, rect, caption, () => Adjust(x, y, _resizing));
    }
}

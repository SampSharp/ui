using System.Numerics;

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

        _moverLeft = PanelPosition(30, 390, 0).X;
        _resizing = false;
        Mode = EditorMode.Mover;
        Render();
    }

    private (UiPrimitive[], UiContent) BuildMover()
    {
        var selected = Element == null ? default : BoundsOf(Element);
        const float top = 140;

        // The panel moves to the other side when the element gets under it, unless that side covers as much of it.
        var other = _moverLeft < ScreenWidth / 2 ? 390 : 30;
        if (Covered(other) < Covered(_moverLeft))
        {
            _moverLeft = other;
        }

        const float center = 110;
        const float middle = 68;
        var step = _moveSteps[_moveStep];

        ButtonModel[] buttons =
        [
            MoveButton(new UiRect(center - 25, middle - 30, 50, 18), "Up", 0, -step),
            MoveButton(new UiRect(center - 25, middle + 18, 50, 18), "Down", 0, step),
            MoveButton(new UiRect(center - 82, middle - 6, 50, 18), "Left", -step, 0),
            MoveButton(new UiRect(center + 32, middle - 6, 50, 18), "Right", step, 0),
            ButtonModel.Panel(new UiRect(center - 25, middle - 6, 50, 18), _resizing ? "Size" : "Move", () =>
            {
                _resizing = !_resizing;
                Render();
            }),
            ButtonModel.Panel(new UiRect(8, 116, 60, 16), "Keys", EnterAdjust),
            ButtonModel.Panel(new UiRect(74, 116, 72, 16), FormattableString.Invariant($"Step: {step}"), () =>
            {
                _moveStep = (_moveStep + 1) % _moveSteps.Length;
                Render();
            }),
            ButtonModel.Panel(new UiRect(152, 116, 60, 16), "Done", EnterCursor)
        ];

        var panel = new MoverPanelModel(Element?.Rect == null ? string.Empty : string.Join(' ', Element.Rect),
            _resizing ? "Size: left/right width, up/down height" : "Position", buttons);
        var model = new MoverModel(new OutlineModel(selected, Color.Red, Element != null), CellOutline(), panel, new Vector2(_moverLeft, top));

        return (_document.Preview, UiContent.Of(EditorViews.Mover, model));

        float Covered(float left)
        {
            var width = Math.Min(left + 220, selected.X + selected.Width) - Math.Max(left, selected.X);
            var height = Math.Min(top + 140, selected.Y + selected.Height) - Math.Max(top, selected.Y);
            return Math.Max(0, width) * Math.Max(0, height);
        }
    }

    private ButtonModel MoveButton(UiRect rect, string caption, float x, float y)
    {
        return ButtonModel.Panel(rect, caption, () => Adjust(x, y, _resizing));
    }
}

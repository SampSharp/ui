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

        var step = _moveSteps[_moveStep];

        var panel = new MoverPanelModel(Element?.Rect == null ? string.Empty : string.Join(' ', Element.Rect),
            _resizing ? "Size: left/right width, up/down height" : "Position",
            MoveButton("Up", 0, -step),
            MoveButton("Down", 0, step),
            MoveButton("Left", -step, 0),
            MoveButton("Right", step, 0),
            ButtonModel.Panel(_resizing ? "Size" : "Move", () =>
            {
                _resizing = !_resizing;
                Render();
            }),
            ButtonModel.Panel("Keys", EnterAdjust),
            ButtonModel.Panel(FormattableString.Invariant($"Step: {step}"), () =>
            {
                _moveStep = (_moveStep + 1) % _moveSteps.Length;
                Render();
            }),
            ButtonModel.Panel("Done", EnterCursor));
        var model = new MoverModel(new OutlineModel(selected, Color.Red, Element != null), CellOutline(), panel, new Vector2(_moverLeft, top));

        return (_document.Preview, UiContent.Of(EditorViews.Mover, model));

        float Covered(float left)
        {
            var width = Math.Min(left + 220, selected.X + selected.Width) - Math.Max(left, selected.X);
            var height = Math.Min(top + 140, selected.Y + selected.Height) - Math.Max(top, selected.Y);
            return Math.Max(0, width) * Math.Max(0, height);
        }
    }

    private ButtonModel MoveButton(string caption, float x, float y)
    {
        return ButtonModel.Panel(caption, () => Adjust(x, y, _resizing));
    }
}

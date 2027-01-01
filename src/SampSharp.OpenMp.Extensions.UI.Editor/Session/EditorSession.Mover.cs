using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

// A cross of buttons which moves or resizes the selected element.
internal sealed partial class EditorSession
{
    private static readonly float[] _moveSteps = [1, 10, 0.1f];

    // What the four directions change.
    private enum AdjustTarget
    {
        Position,
        Size,
        Letters
    }

    private AdjustTarget _target;
    private int _moveStep;
    private float _moverLeft;

    private void EnterMover()
    {
        if (Element == null)
        {
            return;
        }

        _moverLeft = PanelPosition(30, 390, 0).X;
        _target = AdjustTarget.Position;
        Mode = EditorMode.Mover;
        Render();
        Explain("Adjust with the buttons. \"Move\" changes what they do, \"Step\" how far, \"Keys\" uses your keyboard.");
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

        // Another element can have been selected which has no letters.
        if (_target == AdjustTarget.Letters && !HasLetters)
        {
            _target = AdjustTarget.Position;
        }

        var values = Element?.Rect == null ? string.Empty : string.Join(' ', Element.Rect);
        if (_target == AdjustTarget.Letters)
        {
            var (height, width) = LetterSizeOf(Element!);
            values = FormattableString.Invariant($"height {height}, width {width}");
        }

        var panel = new MoverPanelModel(values,
            _target switch
            {
                AdjustTarget.Size => "Size: left/right width, up/down height",
                AdjustTarget.Letters => "Letters: left/right width, up/down height",
                _ => "Position"
            },
            MoveButton("Up", 0, -step),
            MoveButton("Down", 0, step),
            MoveButton("Left", -step, 0),
            MoveButton("Right", step, 0),
            ButtonModel.Panel(_target switch { AdjustTarget.Size => "Size", AdjustTarget.Letters => "Letters", _ => "Move" }, () =>
            {
                _target = _target switch
                {
                    AdjustTarget.Position => AdjustTarget.Size,
                    AdjustTarget.Size when HasLetters => AdjustTarget.Letters,
                    _ => AdjustTarget.Position
                };
                Explain(_target switch
                {
                    AdjustTarget.Size => "Size: the buttons make the element wider, narrower, higher or lower.",
                    AdjustTarget.Letters => "Letters: the buttons make the letters wider, narrower, higher or lower.",
                    _ => "Move: the buttons move the element."
                });
                Render();
            }),
            ButtonModel.Panel("Keys", EnterKeys),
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
        return ButtonModel.Panel(caption, () => Adjust(x, y, _target));
    }

    private bool HasLetters => Element?.Type is "text" or "button";

    // The size of the letters as it is shown: without its own values it follows the rectangle or the default.
    private (float Height, float Width) LetterSizeOf(UiDocumentElement element)
    {
        var height = element.Height ?? (element.Type == "text" ? _document.LocalRectOf(element).Height : new UiTextStyle().Height);
        return (height, element.LetterWidth ?? height);
    }

    // Up makes the letters higher and right makes them wider.
    private void AdjustLetters(float x, float y)
    {
        if (!HasLetters)
        {
            return;
        }

        var (height, width) = LetterSizeOf(Element!);

        _document.Change(elements =>
        {
            var element = elements[_selected];

            if (y != 0)
            {
                element.Height = MathF.Round(float.Clamp(height - y, 0.1f, 100), 2);
            }

            if (x != 0)
            {
                element.LetterWidth = MathF.Round(float.Clamp(width + x, 0.1f, 100), 2);
            }
        });
        Render();
    }
}

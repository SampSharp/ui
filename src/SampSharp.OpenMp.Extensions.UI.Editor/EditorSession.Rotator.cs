using System.Globalization;

namespace SampSharp.Entities.SAMP.UI.Editor;

// Buttons which turn and zoom a model preview. The change is shown, but not applied until it is confirmed.
internal sealed partial class EditorSession
{
    // The panel, the title, four rows of a label and two buttons, and four buttons.
    private const int RotatorTextDraws = 2 + 4 * 5 + 4 * 2;

    private static readonly int[] _angleSteps = [15, 45, 1, 5];
    private readonly float[] _angles = new float[3];
    private float _zoom;
    private int _angleStep;

    private void ShowRotator()
    {
        var rotation = Element?.Rotation;

        for (var i = 0; i < _angles.Length; i++)
        {
            _angles[i] = rotation is { Length: 3 } ? rotation[i] : 0;
        }

        _zoom = Element?.Zoom ?? 1;
        ResumeRotator();
    }

    private void ResumeRotator()
    {
        Mode = EditorMode.Rotator;
        Render();
        _player.SelectTextDraw(Hover);
    }

    private (string Name, string Value)[] RotatorChanges()
    {
        return
        [
            ("rotation", string.Join(' ', _angles.Select(x => x.ToString(CultureInfo.InvariantCulture)))),
            ("zoom", _zoom.ToString(CultureInfo.InvariantCulture))
        ];
    }

    private List<(UiPrimitive, Action?)> BuildRotator()
    {
        var items = new List<(UiPrimitive, Action?)>();
        var preview = _document.PreviewWith(_selected, RotatorChanges());
        items.AddRange(preview.Take(MaxTextDraws - RotatorTextDraws).Select(x => (x with { Selectable = false }, (Action?)null)));

        var element = Element == null ? default : RectOf(Element);
        var left = element.X + element.Width / 2 < ScreenWidth / 2 ? 380f : 40f;
        const float top = 130;

        items.Add((UiPrimitive.Rectangle(new UiRect(left, top, 220, 150), new Color(20, 20, 30, 230), true), null));
        AddLabel(items, new UiRect(left + 5, top + 6, 210, 9), "Rotation and zoom");

        var step = _angleSteps[_angleStep];

        for (var i = 0; i < 4; i++)
        {
            var axis = i;
            var y = top + 22 + i * 21;
            var label = axis < 3
                ? FormattableString.Invariant($"{"XYZ"[axis]}: {_angles[axis]}")
                : FormattableString.Invariant($"zoom: {_zoom}");

            AddLabel(items, new UiRect(left + 10, y + 4, 90, 9), label);
            AddPickerButton(items, new UiRect(left + 110, y, 45, 16), "-", () => Turn(axis, -1));
            AddPickerButton(items, new UiRect(left + 165, y, 45, 16), "+", () => Turn(axis, 1));
        }

        AddPickerButton(items, new UiRect(left + 10, top + 108, 95, 16), $"Step: {step}", () =>
        {
            _angleStep = (_angleStep + 1) % _angleSteps.Length;
            Render();
        });
        AddPickerButton(items, new UiRect(left + 115, top + 108, 95, 16), "Custom", ShowRotationInput);
        AddPickerButton(items, new UiRect(left + 10, top + 129, 95, 16), "Back", EnterCursor);
        AddPickerButton(items, new UiRect(left + 115, top + 129, 95, 16), "Confirm", ConfirmRotation);

        return items;
    }

    // Typed angles are shown in the rotator, where they are still to be confirmed.
    private void ShowRotationInput()
    {
        ShowPropertyInput(("rotation", RotatorChanges()[0].Value), ResumeRotator, value =>
        {
            var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var angles = new float[3];

            if (parts.Length != 0 && (parts.Length != 3 || parts.Where((x, i) =>
                    !float.TryParse(x, NumberStyles.Float, CultureInfo.InvariantCulture, out angles[i]) || !float.IsFinite(angles[i])).Any()))
            {
                ShowDialog(new MessageDialog("Not possible", $"\"{value}\" is not three numbers.", "OK"), _ => ResumeRotator());
                return;
            }

            angles.CopyTo(_angles, 0);
            ResumeRotator();
        });
    }

    // The fourth axis is the zoom.
    private void Turn(int axis, int direction)
    {
        if (axis < 3)
        {
            _angles[axis] = (_angles[axis] + direction * _angleSteps[_angleStep]) % 360;
        }
        else
        {
            // A smaller value is closer.
            _zoom = Math.Max(0.1f, MathF.Round(_zoom + direction * 0.1f, 2));
        }

        Render();
    }

    private void ConfirmRotation()
    {
        var changes = RotatorChanges();
        EnterCursor();

        TryChange(() =>
        {
            foreach (var (name, value) in changes)
            {
                _document.SetProperty(_selected, name, value);
            }
        });

        Render();
    }
}

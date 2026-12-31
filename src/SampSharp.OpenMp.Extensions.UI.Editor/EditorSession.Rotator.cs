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
        EnterPointerMode(EditorMode.Rotator);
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
        AddPreview(items, preview, RotatorTextDraws);

        var left = PanelLeft(40, 380);
        const float top = 130;

        AddPanel(items, new UiRect(left, top, 220, 150));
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
            if (!TryParseAngles(value, out var angles))
            {
                ShowDialog(new MessageDialog("Not possible", $"\"{value}\" is not three numbers.", "OK"), _ => ResumeRotator());
                return;
            }

            angles.CopyTo(_angles, 0);
            ResumeRotator();
        });

        void ResumeRotator()
        {
            EnterPointerMode(EditorMode.Rotator);
        }
    }

    // Nothing is three times zero.
    private static bool TryParseAngles(string value, out float[] angles)
    {
        angles = new float[3];
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
        {
            return true;
        }

        if (parts.Length != angles.Length)
        {
            return false;
        }

        for (var i = 0; i < angles.Length; i++)
        {
            if (!EditorDocument.TryParseNumber(parts[i], out angles[i]))
            {
                return false;
            }
        }

        return true;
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

        // Rotation and zoom are one step in the history.
        _document.BeginGroup();
        TryChange(() =>
        {
            foreach (var (name, value) in changes)
            {
                _document.SetProperty(_selected, name, value);
            }
        });
        _document.EndGroup();

        Render();
    }
}

using System.Globalization;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

// Buttons which turn and zoom a model preview. The change is shown, but not applied until it is confirmed.
internal sealed partial class EditorSession
{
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
        ExplainInChat("rotation");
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

    private (UiPrimitive[], UiContent) BuildRotator()
    {
        var preview = _document.PreviewWith(_selected, RotatorChanges());

        var rows = Enumerable.Range(0, 4).Select(axis =>
        {
            var label = axis < 3
                ? FormattableString.Invariant($"{"XYZ"[axis]}: {_angles[axis]}")
                : FormattableString.Invariant($"zoom: {_zoom}");

            return new RotatorRowModel(label, () => Turn(axis, -1), () => Turn(axis, 1));
        }).ToList();

        var step = ButtonModel.Panel($"Step: {_angleSteps[_angleStep]}", () =>
            {
                _angleStep = (_angleStep + 1) % _angleSteps.Length;
                Render();
            });
        var model = new RotatorModel(rows, step, ButtonModel.Panel("Custom", ShowRotationInput),
            ButtonModel.Panel("Back", EnterCursor), ButtonModel.Panel("Confirm", ConfirmRotation));

        return (preview, EditorViews.Rotator(model, PanelPosition(40, 380, 130)));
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

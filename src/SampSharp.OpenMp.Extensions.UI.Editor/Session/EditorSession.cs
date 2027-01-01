using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

internal sealed partial class EditorSession
{
    private const int MaxTextDraws = 256;

    private const float ScreenWidth = 640;
    private const float ScreenHeight = 448;

    private static readonly TimeSpan _repeatDelay = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan _repeatInterval = TimeSpan.FromMilliseconds(100);
    private static Color Hover => new(0, 255, 255, 128);
    private static readonly string[] _rectNames = ["x", "y", "width", "height"];

    private readonly Player _player;
    private readonly EditorFile _file;
    private readonly EditorDocument _document;
    private readonly EditorScreen _screen;
    private readonly IDialogService _dialogs;
    private readonly TimeProvider _time;
    private readonly Action _closed;
    private readonly List<string> _recentColors;
    private int _selected;
    private readonly Stack<int> _parents = new();
    private DateTimeOffset? _nextStep;
    private Keys _held;
    private Keys _previousKeys;

    public EditorSession(Player player, EditorFile file, EditorDocument document, IUiSurface surface, IDialogService dialogs, TimeProvider time,
        List<string> recentColors, EntityId entity, Action closed)
    {
        _player = player;
        _file = file;
        _document = document;
        _screen = new EditorScreen(surface, player, entity);
        _dialogs = dialogs;
        _time = time;
        _closed = closed;
        _recentColors = recentColors;
    }

    public Player Player => _player;

    public EditorMode Mode { get; private set; } = EditorMode.Cursor;

    public int Selected => _selected;

    private bool IsPanelOpen => Mode is EditorMode.ColorPicker or EditorMode.AssetPicker or EditorMode.Rotator or EditorMode.Mover;

    private UiDocumentElement? Element => _selected < _document.Elements.Count ? _document.Elements[_selected] : null;

    public void Open()
    {
        Render();
        EnterCursor();
    }

    public void Click(EntityId element)
    {
        if (Mode == EditorMode.Cursor || IsPanelOpen)
        {
            _screen.Click(element);
        }
    }

    // The player pressed Esc while selecting. Cancelling the selection from here also raises this, in another mode.
    public void CancelSelection()
    {
        if (Mode == EditorMode.Cursor)
        {
            EnterKeys();
        }
        else if (IsPanelOpen)
        {
            EnterCursor();
        }
    }

    public void Tick()
    {
        if (Mode != EditorMode.Adjust)
        {
            return;
        }

        _player.GetKeys(out var keys, out var upDown, out var leftRight);

        var pressed = keys & ~_previousKeys;
        _previousKeys = keys;

        if ((pressed & Keys.SecondaryAttack) != 0)
        {
            EnterCursor();
            return;
        }

        // Some versions of SampSharp return these signed values as unsigned.
        var x = Math.Sign(unchecked((short)leftRight));
        var y = Math.Sign(unchecked((short)upDown));

        // The help text highlights the modifiers which are held down.
        var held = keys & (Keys.Walk | Keys.Sprint | Keys.Crouch | Keys.Jump);
        if (held != _held)
        {
            _held = held;
            Render();
        }

        if (x == 0 && y == 0)
        {
            _document.EndGroup();
            _nextStep = null;
            return;
        }

        var now = _time.GetUtcNow();
        if (now < _nextStep)
        {
            return;
        }

        if (_nextStep == null)
        {
            _document.BeginGroup();
        }

        _nextStep = now + (_nextStep == null ? _repeatDelay : _repeatInterval);

        var step = (keys & Keys.Crouch) != 0 ? 0.1f : (keys & Keys.Sprint) != 0 ? 10 : 1;
        var target = (keys & Keys.Jump) != 0 ? AdjustTarget.Letters
            : (keys & Keys.Walk) != 0 ? AdjustTarget.Size
            : AdjustTarget.Position;
        Adjust(x * step, y * step, target);
    }

    // A replaced session keeps the cursor: cancelling it would raise the Esc of the player after the next session opened.
    public void Close(bool replaced = false)
    {
        if (Mode == EditorMode.Closed)
        {
            return;
        }

        Mode = EditorMode.Closed;
        _screen.Destroy();
        if (!replaced)
        {
            _player.CancelSelectTextDraw();
        }

        _player.ToggleControllable(true);
        _closed();
    }

    // The entity of the session was destroyed, such as because the player left. The player is left alone.
    public void Discard()
    {
        if (Mode == EditorMode.Closed)
        {
            return;
        }

        Mode = EditorMode.Closed;
        _screen.Destroy();
    }

    private void EnterCursor()
    {
        _document.EndGroup();
        _player.ToggleControllable(true);
        EnterPointerMode(EditorMode.Cursor);
    }

    // A mode in which the player clicks: the cursor or one of the panels.
    private void EnterPointerMode(EditorMode mode)
    {
        Mode = mode;
        Render();
        _player.SelectTextDraw(Hover);
    }

    private void EnterKeys()
    {
        Explain("Adjust with your keys. The bar below shows which keys move, resize or speed up.");
        EnterAdjust();
    }

    private void Explain(string message)
    {
        _player.SendClientMessage(Color.Yellow, message);
    }

    private void EnterAdjust()
    {
        Mode = EditorMode.Adjust;
        _nextStep = null;
        _held = default;
        _previousKeys = Keys.SecondaryAttack;
        _player.CancelSelectTextDraw();
        _player.ToggleControllable(false);
        Render();
    }

    private void Adjust(float x, float y, AdjustTarget target)
    {
        if (target == AdjustTarget.Letters)
        {
            AdjustLetters(x, y);
            return;
        }

        if (Element?.Rect is not { Length: 4 } rect)
        {
            return;
        }

        var resize = target == AdjustTarget.Size;

        var (left, top, width, height) = _document.LocalRectOf(Element);
        var origin = _document.Scope.Cell;
        float[] values = resize
            ? [left, top, float.Clamp(width + x, 1, ScreenWidth), float.Clamp(height + y, 1, ScreenHeight)]
            :
            [
                float.Clamp(left + x, -origin.X, ScreenWidth - 1 - origin.X),
                float.Clamp(top + y, -origin.Y, ScreenHeight - 1 - origin.Y), width, height
            ];

        var first = resize ? 2 : 0;
        int[] changed = [.. new[] { x != 0 ? first : -1, y != 0 ? first + 1 : -1 }.Where(i => i >= 0)];

        var bound = changed.Where(i => rect[i].Binding != null).ToArray();
        if (bound.Length == 0)
        {
            SetRect(values, changed);
            return;
        }

        var names = string.Join(" and ", bound.Select(i => $"{_rectNames[i]} ({rect[i].Binding})"));
        var mode = Mode;
        var message = $"Bound to the model: {names}.\nAdjusting replaces the binding with a fixed number.";

        ShowDialog(new MessageDialog("Overwrite binding", message, "Overwrite", "Back"), response =>
        {
            Resume(mode);

            if (response.Response == DialogResponse.LeftButton)
            {
                SetRect(values, changed);
            }
        });
    }

    // Only the changed values, so that the other bindings are kept.
    private void SetRect(float[] values, int[] changed)
    {
        // Rounded, so that repeated small steps do not add up to values such as 100.29999.
        _document.Change(elements =>
        {
            var rect = elements[_selected].Rect!;

            foreach (var i in changed)
            {
                rect[i] = MathF.Round(values[i], 2);
            }
        });
        Render();
    }

    private void Resume(EditorMode mode)
    {
        if (mode == EditorMode.Adjust)
        {
            EnterAdjust();
            return;
        }

        EnterPointerMode(mode);
    }

    private void Select(int index)
    {
        var count = _document.Elements.Count;
        _selected = count == 0 ? 0 : ((index % count) + count) % count;
        Render();
    }
}

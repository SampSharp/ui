using System.ComponentModel;
using System.Globalization;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// Keeps the text draws of one view up to date with its model.
internal sealed class UiRenderer<TModel>(IUiCanvas canvas, EntityId parent, UiView<TModel> view, TModel model, UiPart part)
    : IUiRenderer where TModel : class
{
    // One slot for each primitive and one after it for its flush, see UiBoxFlush. A slot only has a text draw while it is
    // visible, and what has been sent to it is kept to only send changes.
    private IUiHandle?[] _handles = [];
    private UiPrimitive?[] _applied = [];
    private Action<UiInstance>?[] _clicks = [];
    private HashSet<object> _observed = [];
    private int _isDirty;
    private bool _isReleased;

    // The player whose components the view shows; none for the shared part of a view.
    public Player? Viewer { get; init; }

    // The culture with which the view is formatted; that of the thread if there is none.
    public Func<CultureInfo?>? Culture { get; set; }

    public Action<IUiRenderer>? Invalidated { get; set; }

    // For the shared part: whether the view has elements which each player has their own of, and that this changed.
    public bool HasPersonal { get; private set; }

    public Action? PersonalChanged { get; set; }

    // For the personal part: there is nothing to render while the view has no personal elements.
    public Func<bool>? Needed { get; set; }

    // The number of text draws which the view holds now.
    public int TextDraws => _handles.Count(x => x != null);

    public void Render()
    {
        if (Needed?.Invoke() == false)
        {
            Observe([]);
            ReleaseAll();
            return;
        }

        var next = new UiPrimitive[view.PrimitiveCount];
        var clicks = new Action<UiInstance>?[next.Length];
        HashSet<object> observed = new(ReferenceEqualityComparer.Instance);
        var frame = new UiFrame(next, clicks, default, observed);
        frame.Observe(model);

        using (new UiCulture(Culture?.Invoke()))
        using (new UiViewer(Viewer, observed))
        {
            view.Render(model, frame);
        }

        Observe(observed);
        TakePart(next);
        (next, _clicks) = AddFlushes(next, clicks);

        if (_handles.Length == 0)
        {
            _handles = new IUiHandle?[next.Length];
            _applied = new UiPrimitive?[next.Length];
        }

        for (var i = 0; i < next.Length; i++)
        {
            if (!next[i].Visible)
            {
                Release(i);
            }
        }

        if (!TryPlace(next))
        {
            // The others are in the way; place all of them again from the lowest free ID.
            ReleaseAll();

            if (!TryPlace(next))
            {
                ReleaseAll();
                var needed = next.Count(x => x.Visible);

                throw new InvalidOperationException(part == UiPart.Shared
                    ? $"The server has no global text draws left for the {needed} of this shared view."
                    : $"The player has no text draws left for the {needed} of this view.");
            }
        }

        for (var i = 0; i < next.Length; i++)
        {
            if (_handles[i] is { } handle && _applied[i] != next[i])
            {
                handle.Apply(next[i], _applied[i]);
                _applied[i] = next[i];
            }
        }
    }

    // Changes are collected until the next server tick. Models may be changed on any thread.
    public void Invalidate()
    {
        if (Interlocked.Exchange(ref _isDirty, 1) == 0)
        {
            Invalidated?.Invoke(this);
        }
    }

    public void Flush()
    {
        Interlocked.Exchange(ref _isDirty, 0);

        if (!_isReleased)
        {
            Render();
        }
    }

    // Removes the text draws and stops following the models.
    public void Release()
    {
        _isReleased = true;
        Observe([]);
        ReleaseAll();
    }

    public bool Click(EntityId element, UiInstance clicker)
    {
        for (var i = 0; i < _handles.Length; i++)
        {
            if (_handles[i]?.Id == element)
            {
                _clicks[i]?.Invoke(clicker);
                return true;
            }
        }

        return false;
    }

    // Keeps the elements of this part of a shared view.
    private void TakePart(UiPrimitive[] primitives)
    {
        if (part == UiPart.All)
        {
            return;
        }

        var hasPersonal = RaisePersonal(primitives);

        for (var i = 0; i < primitives.Length; i++)
        {
            if (primitives[i].Personal != (part == UiPart.Personal))
            {
                primitives[i] = primitives[i] with { Visible = false };
            }
        }

        if (part == UiPart.Shared && hasPersonal != HasPersonal)
        {
            HasPersonal = hasPersonal;
            PersonalChanged?.Invoke();
        }
    }

    // Global text draws are drawn below all player text draws, so what lies on top of a personal element is personal too.
    // This follows from where the elements are, also while they are hidden, so that it is the same for all players. True if
    // there is a personal element.
    private static bool RaisePersonal(UiPrimitive[] primitives)
    {
        var below = new List<UiPrimitive>();

        for (var i = 0; i < primitives.Length; i++)
        {
            for (var j = 0; j < below.Count && !primitives[i].Personal; j++)
            {
                if (below[j].Overlaps(primitives[i]))
                {
                    primitives[i] = primitives[i] with { Personal = true };
                }
            }

            if (primitives[i].Personal)
            {
                below.Add(primitives[i]);
            }
        }

        return below.Count > 0;
    }

    // Gives each visible slot a text draw which is drawn on top of the one before it. Those which are no longer in order,
    // because one was placed below them, move up.
    private bool TryPlace(UiPrimitive[] primitives)
    {
        var last = -1;

        for (var i = 0; i < primitives.Length; i++)
        {
            if (!primitives[i].Visible)
            {
                continue;
            }

            if (_handles[i] is not { } handle || handle.Order <= last)
            {
                Release(i);
                handle = canvas.TryCreate(parent, last);

                if (handle == null)
                {
                    return false;
                }

                _handles[i] = handle;
            }

            last = handle.Order;
        }

        return true;
    }

    private void Release(int slot)
    {
        _handles[slot]?.Destroy();
        _handles[slot] = null;
        _applied[slot] = null;
    }

    private void ReleaseAll()
    {
        for (var i = 0; i < _handles.Length; i++)
        {
            Release(i);
        }
    }

    private static (UiPrimitive[], Action<UiInstance>?[]) AddFlushes(UiPrimitive[] primitives, Action<UiInstance>?[] clicks)
    {
        var drawn = new UiPrimitive[primitives.Length * 2];
        var drawnClicks = new Action<UiInstance>?[drawn.Length];

        for (var i = 0; i < primitives.Length; i++)
        {
            drawn[i * 2] = primitives[i];
            drawnClicks[i * 2] = clicks[i];
        }

        foreach (var index in UiBoxFlush.After(primitives))
        {
            drawn[index * 2 + 1] = UiBoxFlush.For(primitives[index]);
        }

        return (drawn, drawnClicks);
    }

    // The model of the view and those of its components may change between renders.
    private void Observe(HashSet<object> models)
    {
        foreach (var observed in _observed.Where(x => !models.Contains(x)))
        {
            UiChanges.Unsubscribe(observed, Invalidate);

            if (observed is INotifyPropertyChanged notifier)
            {
                notifier.PropertyChanged -= OnModelChanged;
            }
        }

        foreach (var observed in models.Where(x => !_observed.Contains(x)))
        {
            UiChanges.Subscribe(observed, Invalidate);

            if (observed is INotifyPropertyChanged notifier)
            {
                notifier.PropertyChanged += OnModelChanged;
            }
        }

        _observed = models;
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        Invalidate();
    }
}

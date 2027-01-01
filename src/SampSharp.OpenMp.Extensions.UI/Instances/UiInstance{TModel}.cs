using System.Globalization;
using System.ComponentModel;

namespace SampSharp.Entities.SAMP.UI;

/// <summary>
/// A view which is shown to a player.
/// </summary>
/// <typeparam name="TModel">The type of the model.</typeparam>
public sealed class UiInstance<TModel> : UiInstance where TModel : class
{
    private readonly UiView<TModel> _view;
    private readonly IUiSurface _surface;
    private readonly EntityId _parent;
    private readonly UiPart _part;
    // One slot for each primitive and one after it for its flush, see UiBoxFlush. A slot only has a text draw while it is
    // visible, and what has been sent to it is kept to only send changes.
    private IUiHandle?[] _handles = [];
    private UiPrimitive?[] _applied = [];
    private Action<UiInstance>?[] _clicks = [];
    private HashSet<object> _observed = [];

    internal UiInstance(IUiSurface surface, Player player, EntityId parent, UiView<TModel> view, TModel model,
        UiPart part = UiPart.All) : base(player)
    {
        _part = part;
        _view = view;
        Model = model;
        _surface = surface;
        _parent = parent;
    }

    private UiInstance(UiInstance owner, TModel model) : base(owner.Player, owner)
    {
        _view = null!;
        _surface = null!;
        Model = model;
    }

    // The instance which click handlers of a component receive.
    internal static UiInstance<TModel> For(UiInstance root, TModel model)
    {
        return root is UiInstance<TModel> typed && ReferenceEquals(typed.Model, model) ? typed : new UiInstance<TModel>(root, model);
    }

    /// <summary>
    /// Gets the model which provides the values of the view.
    /// </summary>
    public TModel Model { get; }

    // The number of text draws which the view holds now.
    internal int TextDraws => _handles.Count(x => x != null);

    internal void Open()
    {
        Refresh();
    }

    /// <inheritdoc />
    public override void Refresh()
    {
        ObjectDisposedException.ThrowIf(IsClosed, this);

        if (Owner != null)
        {
            Owner.Refresh();
            return;
        }

        var next = new UiPrimitive[_view.PrimitiveCount];
        var clicks = new Action<UiInstance>?[next.Length];
        HashSet<object> observed = new(ReferenceEqualityComparer.Instance);
        var frame = new UiFrame(next, clicks, default, observed);
        frame.Observe(Model);

        using (new UiCulture(Culture?.Invoke()))
        using (new UiViewer(_part == UiPart.Shared ? null : Player, observed))
        {
            _view.Render(Model, frame);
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

                throw new InvalidOperationException(_part == UiPart.Shared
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

    /// <inheritdoc />
    public override void Close()
    {
        if (IsClosed)
        {
            return;
        }

        if (Owner != null)
        {
            Owner.Close();
            return;
        }

        IsClosed = true;
        Observe([]);

        Closed?.Invoke(this);

        ReleaseAll();
    }

    internal override void Click(EntityId element)
    {
        Click(element, this);
    }

    // For a shared view the handler receives the instance of the player who clicked.
    internal bool Click(EntityId element, UiInstance clicker)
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
        if (_part == UiPart.All)
        {
            return;
        }

        RaisePersonal(primitives);

        for (var i = 0; i < primitives.Length; i++)
        {
            if (primitives[i].Personal != (_part == UiPart.Personal))
            {
                primitives[i] = primitives[i] with { Visible = false };
            }
        }
    }

    // Global text draws are drawn below all player text draws, so what lies on top of a personal element is personal too.
    // This follows from where the elements are, also while they are hidden, so that it is the same for all players.
    private static void RaisePersonal(UiPrimitive[] primitives)
    {
        for (var i = 1; i < primitives.Length; i++)
        {
            for (var j = 0; j < i && !primitives[i].Personal; j++)
            {
                if (primitives[j].Personal && primitives[j].Overlaps(primitives[i]))
                {
                    primitives[i] = primitives[i] with { Personal = true };
                }
            }
        }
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
                handle = _surface.TryCreate(Player, _parent, last);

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
        foreach (var model in _observed.Where(x => !models.Contains(x)))
        {
            UiChanges.Unsubscribe(model, Invalidate);

            if (model is INotifyPropertyChanged notifier)
            {
                notifier.PropertyChanged -= OnModelChanged;
            }
        }

        foreach (var model in models.Where(x => !_observed.Contains(x)))
        {
            UiChanges.Subscribe(model, Invalidate);

            if (model is INotifyPropertyChanged notifier)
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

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
    private IReadOnlyList<IUiHandle> _handles = [];
    // The primitives after which there is an extra text draw, see UiBoxFlush.
    private readonly SortedSet<int> _flushes = [];
    private UiPrimitive[]? _rendered;
    private Action<UiInstance>?[] _clicks = [];
    private HashSet<object> _observed = [];

    internal UiInstance(IUiSurface surface, Player player, EntityId parent, UiView<TModel> view, TModel model) : base(player)
    {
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
        {
            _view.Render(Model, frame);
        }

        Observe(observed);
        CreateHandles(next);
        (next, _clicks) = AddFlushes(next, clicks);

        for (var i = 0; i < next.Length; i++)
        {
            UiPrimitive? previous = _rendered == null ? null : _rendered[i];

            if (previous != next[i])
            {
                _handles[i].Apply(next[i], previous);
            }
        }

        _rendered = next;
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

        foreach (var handle in _handles)
        {
            handle.Destroy();
        }
    }

    internal override void Click(EntityId element)
    {
        for (var i = 0; i < _handles.Count; i++)
        {
            if (_handles[i].Id == element && _rendered?[i].Visible == true)
            {
                _clicks[i]?.Invoke(this);
                return;
            }
        }
    }

    // The text draws are made once it is known where flushes are needed. As the drawing order depends on their IDs, all are
    // made again when one is needed in a new place.
    private void CreateHandles(UiPrimitive[] primitives)
    {
        var added = false;

        foreach (var index in UiBoxFlush.After(primitives))
        {
            added |= _flushes.Add(index);
        }

        var count = primitives.Length + _flushes.Count;

        if (!added && _handles.Count == count)
        {
            return;
        }

        foreach (var handle in _handles)
        {
            handle.Destroy();
        }

        _handles = [];
        _rendered = null;
        _handles = _surface.Create(Player, count, _parent);
    }

    private (UiPrimitive[], Action<UiInstance>?[]) AddFlushes(UiPrimitive[] primitives, Action<UiInstance>?[] clicks)
    {
        if (_flushes.Count == 0)
        {
            return (primitives, clicks);
        }

        var needed = UiBoxFlush.After(primitives).ToHashSet();
        var drawn = new List<UiPrimitive>(primitives.Length + _flushes.Count);
        var drawnClicks = new List<Action<UiInstance>?>(drawn.Capacity);

        for (var i = 0; i < primitives.Length; i++)
        {
            drawn.Add(primitives[i]);
            drawnClicks.Add(clicks[i]);

            if (_flushes.Contains(i))
            {
                drawn.Add(needed.Contains(i) ? UiBoxFlush.For(primitives[i]) : default);
                drawnClicks.Add(null);
            }
        }

        return ([.. drawn], [.. drawnClicks]);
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

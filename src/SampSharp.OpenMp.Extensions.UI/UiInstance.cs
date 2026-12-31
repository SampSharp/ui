using System.Globalization;
using System.ComponentModel;

namespace SampSharp.Entities.SAMP.UI;

/// <summary>
/// A view which is shown to a player.
/// </summary>
public abstract class UiInstance
{
    private int _isDirty;
    private bool _isClosed;
    private readonly UiInstance? _owner;

    // An instance for a component has an owner: the instance of the view which contains it.
    private protected UiInstance(Player player, UiInstance? owner = null)
    {
        Player = player;
        _owner = owner;
    }

    private protected UiInstance? Owner => _owner;

    /// <summary>
    /// Gets the player to whom the view is shown.
    /// </summary>
    public Player Player { get; }

    /// <summary>
    /// Gets a value indicating whether this instance has been closed.
    /// </summary>
    public bool IsClosed
    {
        get => _owner?.IsClosed ?? _isClosed;
        private protected set => _isClosed = value;
    }

    internal Action<UiInstance>? Invalidated { get; set; }

    internal Action<UiInstance>? Closed { get; set; }

    // The culture with which the view is formatted; that of the thread if there is none.
    internal Func<CultureInfo?>? Culture { get; set; }

    internal abstract IEnumerable<EntityId> Elements { get; }

    /// <summary>
    /// Shows the current values of the model to the player. Only needed for models which do not tell about their changes,
    /// see <see cref="UiModelExtensions" />.
    /// </summary>
    public abstract void Refresh();

    /// <summary>
    /// Removes the view from the screen of the player.
    /// </summary>
    public abstract void Close();

    internal abstract void Click(EntityId element);

    // Changes are collected until the next server tick. Models may be changed on any thread.
    private protected void Invalidate()
    {
        if (Interlocked.Exchange(ref _isDirty, 1) == 0)
        {
            Invalidated?.Invoke(this);
        }
    }

    // Renders again on the next tick.
    internal void Redraw()
    {
        Invalidate();
    }

    internal void Flush()
    {
        Interlocked.Exchange(ref _isDirty, 0);

        if (!IsClosed)
        {
            Refresh();
        }
    }
}

/// <summary>
/// A view which is shown to a player.
/// </summary>
/// <typeparam name="TModel">The type of the model.</typeparam>
public sealed class UiInstance<TModel> : UiInstance where TModel : class
{
    private readonly UiView<TModel> _view;
    private readonly IReadOnlyList<IUiHandle> _handles;
    private UiPrimitive[]? _rendered;
    private Action<UiInstance>?[] _clicks = [];
    private HashSet<object> _observed = [];

    internal UiInstance(IUiSurface surface, Player player, UiView<TModel> view, TModel model) : base(player)
    {
        _view = view;
        Model = model;
        _handles = surface.Create(player, view.PrimitiveCount);
    }

    private UiInstance(UiInstance owner, TModel model) : base(owner.Player, owner)
    {
        _view = null!;
        _handles = [];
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

    internal override IEnumerable<EntityId> Elements => _handles.Select(x => x.Id);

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
        _clicks = clicks;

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

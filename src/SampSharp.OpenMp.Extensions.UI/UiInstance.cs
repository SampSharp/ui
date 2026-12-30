using System.ComponentModel;

namespace SampSharp.Entities.SAMP.UI;

/// <summary>
/// A view which is shown to a player.
/// </summary>
public abstract class UiInstance
{
    private int _isDirty;

    private protected UiInstance(Player player)
    {
        Player = player;
    }

    /// <summary>
    /// Gets the player to whom the view is shown.
    /// </summary>
    public Player Player { get; }

    /// <summary>
    /// Gets a value indicating whether this instance has been closed.
    /// </summary>
    public bool IsClosed { get; private protected set; }

    internal Action<UiInstance>? Invalidated { get; set; }

    internal Action<UiInstance>? Closed { get; set; }

    internal abstract IEnumerable<EntityId> Elements { get; }

    /// <summary>
    /// Shows the current values of the model to the player. Only needed for models which do not implement
    /// <see cref="INotifyPropertyChanged" />.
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

    internal UiInstance(IUiSurface surface, Player player, UiView<TModel> view, TModel model) : base(player)
    {
        _view = view;
        Model = model;
        _handles = surface.Create(player, view.PrimitiveCount);
    }

    /// <summary>
    /// Gets the model which provides the values of the view.
    /// </summary>
    public TModel Model { get; }

    internal override IEnumerable<EntityId> Elements => _handles.Select(x => x.Id);

    internal void Open()
    {
        if (Model is INotifyPropertyChanged notifier)
        {
            notifier.PropertyChanged += OnModelChanged;
        }

        Refresh();
    }

    /// <inheritdoc />
    public override void Refresh()
    {
        ObjectDisposedException.ThrowIf(IsClosed, this);

        var next = _view.Render(Model);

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

        IsClosed = true;

        if (Model is INotifyPropertyChanged notifier)
        {
            notifier.PropertyChanged -= OnModelChanged;
        }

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
                _view.GetClickHandler(i)?.Invoke(this);
                return;
            }
        }
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        Invalidate();
    }
}

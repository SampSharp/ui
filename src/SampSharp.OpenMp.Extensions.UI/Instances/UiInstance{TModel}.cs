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

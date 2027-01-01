using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// A view with one model which is shown to a number of players. Its elements are global text draws, which all of them see
/// the same. Elements which are personal, because they show a component of the player, lie on top of a personal element or
/// are marked so, are player text draws and are drawn on top.
/// </summary>
/// <typeparam name="TModel">The type of the model.</typeparam>
public sealed class UiSharedInstance<TModel> : IUiSharedView where TModel : class
{
    private readonly Dictionary<Player, UiInstance<TModel>> _viewers = [];
    private readonly UiService _service;
    private readonly UiView<TModel> _view;

    // Only while at least one player sees the view.
    private UiRenderer<TModel>? _renderer;
    private UiGlobalCanvas? _canvas;
    private UiSharedViewComponent? _component;

    internal UiSharedInstance(UiService service, UiView<TModel> view, TModel model)
    {
        _service = service;
        _view = view;
        Model = model;
    }

    /// <summary>
    /// Gets the model which provides the values of the view.
    /// </summary>
    public TModel Model { get; }

    /// <summary>
    /// Gets the players to whom the view is shown.
    /// </summary>
    public IReadOnlyList<Player> Players => [.. _viewers.Keys];

    /// <summary>
    /// Gets a value indicating whether this view has been closed.
    /// </summary>
    public bool IsClosed { get; private set; }

    /// <summary>
    /// Occurs when the view is closed with <see cref="Close" />. It does not occur when the last player is removed or leaves,
    /// after which the view can still be shown to others.
    /// </summary>
    public event EventHandler? Closed;

    internal bool HasPersonal => _renderer?.HasPersonal == true;

    /// <summary>
    /// Shows the view to a player. A click handler receives the instance of the player who clicked.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <exception cref="InvalidOperationException">There are no text draws left.</exception>
    public void Add(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        ObjectDisposedException.ThrowIf(IsClosed, this);

        if (_viewers.ContainsKey(player))
        {
            return;
        }

        if (_renderer == null)
        {
            Open();
        }

        _canvas!.Add(player);

        try
        {
            var viewer = _service.ShowPersonal(player, _view, this);
            _viewers[player] = viewer;
        }
        catch
        {
            Forget(player);
            throw;
        }
    }

    /// <summary>
    /// Removes the view from the screen of a player.
    /// </summary>
    /// <param name="player">The player.</param>
    public void Remove(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);

        if (_viewers.TryGetValue(player, out var viewer))
        {
            viewer.Close();
        }
    }

    /// <summary>
    /// Shows the current values of the model to the players. Only needed for models which do not tell about their changes,
    /// see <see cref="UiModelExtensions" />.
    /// </summary>
    public void Refresh()
    {
        ObjectDisposedException.ThrowIf(IsClosed, this);

        _renderer?.Render();

        foreach (var viewer in _viewers.Values.ToArray())
        {
            viewer.Refresh();
        }
    }

    /// <summary>
    /// Removes the view from the screens of all players. It cannot be shown again.
    /// </summary>
    public void Close()
    {
        if (IsClosed)
        {
            return;
        }

        CloseViewers();
        IsClosed = true;
        Closed?.Invoke(this, EventArgs.Empty);
    }

    // The view of a player was closed, which may be because the player left.
    internal void Forget(Player player)
    {
        _viewers.Remove(player);
        _canvas?.Remove(player);

        if (_viewers.Count == 0)
        {
            Shut();
        }
    }

    void IUiSharedView.Redraw()
    {
        _renderer?.Invalidate();
    }

    bool IUiSharedView.Click(Player player, EntityId element)
    {
        return _renderer != null && _viewers.TryGetValue(player, out var viewer) && _renderer.Click(element, viewer);
    }

    void IUiSharedView.Discard()
    {
        CloseViewers();
    }

    private void Open()
    {
        _component = _service.CreateSharedView(this);
        _canvas = _service.CreateCanvas();
        _renderer = _service.CreateRenderer(_canvas, _component.Entity, _view, Model);
        _renderer.PersonalChanged = RedrawViewers;

        try
        {
            _renderer.Render();
        }
        catch
        {
            Shut();
            throw;
        }
    }

    private void Shut()
    {
        if (_renderer is not { } renderer)
        {
            return;
        }

        var component = _component!;
        _renderer = null;
        _canvas = null;
        _component = null;

        renderer.Release();
        _service.DestroySharedView(component);
    }

    private void CloseViewers()
    {
        foreach (var viewer in _viewers.Values.ToArray())
        {
            viewer.Close();
        }
    }

    // The players need text draws of their own now, or no longer.
    private void RedrawViewers()
    {
        foreach (var viewer in _viewers.Values)
        {
            viewer.Redraw();
        }
    }
}

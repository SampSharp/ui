namespace SampSharp.Entities.SAMP.UI;

/// <summary>
/// A view with one model which is shown to a number of players. Its elements are global text draws, which all of them see
/// the same. Elements which are personal, because they show a component of the player, lie on top of a personal element or
/// are marked so, are player text draws and are drawn on top.
/// </summary>
/// <typeparam name="TModel">The type of the model.</typeparam>
public sealed class UiSharedInstance<TModel> : IUiSharedView where TModel : class
{
    private readonly Dictionary<Player, UiInstance<TModel>> _viewers = [];
    private readonly UiGlobalSurface _surface;
    private readonly Func<Player, UiInstance<TModel>> _show;
    private readonly Func<UiInstance<TModel>> _create;
    private readonly Action<IUiSharedView, bool> _active;
    private UiInstance<TModel>? _shared;

    internal UiSharedInstance(TModel model, UiGlobalSurface surface, Func<UiInstance<TModel>> create,
        Func<Player, UiInstance<TModel>> show, Action<IUiSharedView, bool> active)
    {
        Model = model;
        _surface = surface;
        _create = create;
        _show = show;
        _active = active;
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
    /// Shows the view to a player. A click handler receives the instance of the player who clicked.
    /// </summary>
    /// <param name="player">The player.</param>
    public void Add(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        ObjectDisposedException.ThrowIf(IsClosed, this);

        if (_viewers.ContainsKey(player))
        {
            return;
        }

        if (_shared == null)
        {
            var shared = _create();
            shared.Open();
            _shared = shared;
            _active(this, true);
        }

        _surface.Add(player);

        try
        {
            var viewer = _show(player);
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

        _shared?.Refresh();

        foreach (var viewer in _viewers.Values.ToArray())
        {
            viewer.Refresh();
        }
    }

    /// <summary>
    /// Removes the view from the screens of all players.
    /// </summary>
    public void Close()
    {
        foreach (var viewer in _viewers.Values.ToArray())
        {
            viewer.Close();
        }

        IsClosed = true;
    }

    // The view of a player was closed, which may be because the player left.
    internal void Forget(Player player)
    {
        _viewers.Remove(player);
        _surface.Remove(player);

        if (_viewers.Count == 0)
        {
            _shared?.Close();
            _shared = null;
            _active(this, false);
        }
    }

    void IUiSharedView.Redraw()
    {
        _shared?.Redraw();
    }

    bool IUiSharedView.Click(Player player, EntityId element)
    {
        if (_shared == null || !_viewers.TryGetValue(player, out var viewer))
        {
            return false;
        }

        return _shared.Click(element, viewer);
    }
}

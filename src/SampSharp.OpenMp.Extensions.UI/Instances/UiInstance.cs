using System.Globalization;
using System.ComponentModel;

namespace SampSharp.Entities.SAMP.UI;

// The elements of a view which an instance shows: all of them, or for a shared view those for everyone or for one player.
internal enum UiPart
{
    All,
    Shared,
    Personal
}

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

    internal Action<string>? Warned { get; set; }

    internal void Warn(string message)
    {
        (_owner ?? this).Warned?.Invoke(message);
    }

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

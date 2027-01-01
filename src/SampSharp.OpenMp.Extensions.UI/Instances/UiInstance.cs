using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// The elements of a view which are shown by text draws: all of them, or for a shared view those for everyone or for one
// player.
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
    public abstract bool IsClosed { get; }

    /// <summary>
    /// Occurs when the view is removed from the screen of the player: when it is closed and when the player leaves.
    /// </summary>
    public abstract event EventHandler? Closed;

    /// <summary>
    /// Shows the current values of the model to the player. Only needed for models which do not tell about their changes,
    /// see <see cref="UiModelExtensions" />.
    /// </summary>
    public abstract void Refresh();

    /// <summary>
    /// Removes the view from the screen of the player.
    /// </summary>
    public abstract void Close();

    // Renders again on the next tick.
    internal abstract void Redraw();

    internal abstract void Click(EntityId element);

    internal abstract void Warn(string message);
}

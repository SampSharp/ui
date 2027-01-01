namespace SampSharp.Entities.SAMP.UI;

// The text draws of one player.
internal sealed class UiPlayerCanvas(IUiSurface surface, Player player) : IUiCanvas
{
    public IUiHandle? TryCreate(EntityId parent, int above)
    {
        return surface.TryCreate(player, parent, above);
    }
}

using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// Separates the logic of views from the text draws, so it can be tested without a server.
internal interface IUiSurface
{
    // One text draw of the player which is drawn on top of those with an order up to "above", or null if there is none left
    // there.
    IUiHandle? TryCreate(Player player, EntityId parent, int above);

    // The number of text draws which the player can still get.
    int Free(Player player);

    // A global text draw with an order above "above" which shows the state to nobody yet, or null if there is none.
    IUiSharedTextDraw? TryCreateShared(in UiPrimitive state, EntityId parent, int above);
}

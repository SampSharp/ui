using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// A shared view which is on the screen of at least one player.
internal interface IUiSharedView
{
    void Redraw();

    bool Click(Player player, EntityId element);

    // Removes it from the screens of all players, because its entity is destroyed.
    void Discard();
}

namespace SampSharp.Entities.SAMP.UI;

// A shared view which is on the screen of at least one player.
internal interface IUiSharedView
{
    void Redraw();

    bool Click(Player player, EntityId element);
}

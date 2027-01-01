using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// A global text draw, which each player who sees the same element is shown.
internal interface IUiSharedTextDraw
{
    EntityId Id { get; }

    // Clients draw global text draws in this order, and all of them below the player text draws.
    int Order { get; }

    // Changes what it shows. True if players need to be shown it again to see all of the change.
    bool Apply(in UiPrimitive state, UiPrimitive? previous);

    void Show(Player player);

    void Hide(Player player);

    void Destroy();
}

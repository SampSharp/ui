namespace SampSharp.Entities.SAMP.UI;

// Separates the logic of views from the text draws, so it can be tested without a server.
internal interface IUiSurface
{
    // The handles are returned in drawing order: later ones are drawn on top.
    IReadOnlyList<IUiHandle> Create(Player player, int count);
}

internal interface IUiHandle
{
    EntityId Id { get; }

    void Apply(in UiPrimitive state, UiPrimitive? previous);

    void Destroy();
}

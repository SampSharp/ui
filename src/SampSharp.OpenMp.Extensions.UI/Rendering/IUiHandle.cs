namespace SampSharp.Entities.Extensions.UI;

internal interface IUiHandle
{
    EntityId Id { get; }

    // Clients draw in this order, which is that of the text draw IDs.
    int Order { get; }

    void Apply(in UiPrimitive state, UiPrimitive? previous);

    void Destroy();
}

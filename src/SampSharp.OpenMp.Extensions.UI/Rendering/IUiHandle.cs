namespace SampSharp.Entities.SAMP.UI;

internal interface IUiHandle
{
    EntityId Id { get; }

    void Apply(in UiPrimitive state, UiPrimitive? previous);

    void Destroy();
}

namespace SampSharp.Entities.Extensions.UI.Editor.Tests;

internal sealed class FakeHandle(IEntityManager entities, int order) : IUiHandle
{
    public EntityId Id { get; } = EntityId.NewEntityId();

    public int Order { get; } = order;

    public List<UiPrimitive> Applied { get; } = [];

    public bool Destroyed { get; private set; }

    public void Apply(in UiPrimitive state, UiPrimitive? previous)
    {
        Applied.Add(state);
    }

    public void Destroy()
    {
        Destroyed = true;
        entities.Destroy(Id);
    }
}

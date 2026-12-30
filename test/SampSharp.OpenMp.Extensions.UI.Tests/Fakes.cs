namespace SampSharp.Entities.SAMP.UI.Tests;

internal sealed class FakeSurface : IUiSurface
{
    public List<FakeHandle> Handles { get; } = [];

    public IReadOnlyList<IUiHandle> Create(Player player, int count)
    {
        var created = Enumerable.Range(0, count).Select(_ => new FakeHandle()).ToList();
        Handles.AddRange(created);
        return created;
    }
}

internal sealed class FakeHandle : IUiHandle
{
    public EntityId Id { get; } = EntityId.NewEntityId();

    public List<UiPrimitive> Applied { get; } = [];

    public bool Destroyed { get; private set; }

    public void Apply(in UiPrimitive state, UiPrimitive? previous)
    {
        Applied.Add(state);
    }

    public void Destroy()
    {
        Destroyed = true;
    }
}

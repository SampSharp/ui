namespace SampSharp.Entities.SAMP.UI.Editor.Tests;

internal sealed class FakeSurface : IUiSurface
{
    public List<FakeHandle> Handles { get; } = [];

    // The entity manager of the ECS itself, which is internal. The text draws are entities in it, as real ones are.
    public IEntityManager Entities { get; } = (IEntityManager)Activator.CreateInstance(
        typeof(IEntityManager).Assembly.GetType("SampSharp.Entities.EntityManager", true)!)!;

    public IReadOnlyList<IUiHandle> Create(Player player, int count, EntityId parent)
    {
        var created = Enumerable.Range(0, count).Select(_ => new FakeHandle(Entities)).ToList();

        foreach (var handle in created)
        {
            Entities.AddComponent<FakeTextDraw>(handle.Id, parent);
        }

        Handles.AddRange(created);
        return created;
    }

    private sealed class FakeTextDraw : Component;
}

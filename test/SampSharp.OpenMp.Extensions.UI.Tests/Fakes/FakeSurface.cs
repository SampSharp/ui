using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Tests;

internal sealed class FakeSurface : IUiSurface
{
    public List<FakeHandle> Handles { get; } = [];

    // The entity manager of the ECS itself, which is internal. The text draws are entities in it, as real ones are.
    public IEntityManager Entities { get; } = (IEntityManager)Activator.CreateInstance(
        typeof(IEntityManager).Assembly.GetType("SampSharp.Entities.EntityManager", true)!)!;

    // The number of text draws which a player has.
    public int Capacity { get; set; } = 256;

    public int Free(Player player)
    {
        return Capacity - Handles.Count(x => !x.Destroyed);
    }

    public IUiHandle? TryCreate(Player player, EntityId parent, int above)
    {
        var used = Handles.Where(x => !x.Destroyed).Select(x => x.Order).ToHashSet();

        for (var order = above + 1; order < Capacity; order++)
        {
            if (!used.Contains(order))
            {
                var handle = new FakeHandle(Entities, order);
                Entities.AddComponent<FakeTextDraw>(handle.Id, parent);
                Handles.Add(handle);
                return handle;
            }
        }

        return null;
    }

    public List<FakeSharedTextDraw> Shared { get; } = [];

    public int SharedCapacity { get; set; } = 2048;

    public IUiSharedTextDraw? TryCreateShared(in UiPrimitive state, EntityId parent, int above)
    {
        var used = Shared.Where(x => !x.Destroyed).Select(x => x.Order).ToHashSet();
        var order = 0;

        while (used.Contains(order))
        {
            order++;
        }

        if (order <= above || order >= SharedCapacity)
        {
            return null;
        }

        var textDraw = new FakeSharedTextDraw(state, order) { Parent = parent };
        Shared.Add(textDraw);
        return textDraw;
    }

    private sealed class FakeTextDraw : Component;
}

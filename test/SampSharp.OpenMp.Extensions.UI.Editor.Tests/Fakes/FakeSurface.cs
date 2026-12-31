using Shouldly;

namespace SampSharp.Entities.SAMP.UI.Editor.Tests;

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

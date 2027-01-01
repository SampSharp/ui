using Moq;
using Moq.Protected;
using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.Extensions.UI.Tests;

internal static class TestPlayer
{
    public static Player Create()
    {
        var player = new Mock<Player>(MockBehavior.Loose, null!, default(IPlayer));
        player.Setup(x => x.Entity).Returns(EntityId.NewEntityId());
        return player.Object;
    }

    // A player which is a component of an entity, so that it can be found from the entities below it.
    public static Player Add(IEntityManager entities)
    {
        var player = new Mock<Player>(MockBehavior.Loose, null!, default(IPlayer)) { CallBase = true };
        player.Protected().Setup("OnDestroyComponent");
        entities.AddComponent(EntityId.NewEntityId(), default, player.Object);
        return player.Object;
    }
}

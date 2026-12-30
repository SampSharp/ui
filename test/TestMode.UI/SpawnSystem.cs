using System.Numerics;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;

namespace TestMode.UI;

public class SpawnSystem : ISystem
{
    [Event]
    public void OnGameModeInit(IServerService server)
    {
        server.AddPlayerClass(new PlayerSpawnData(0, 3, new Vector3(0, 0, 10), 0, []));
    }
}

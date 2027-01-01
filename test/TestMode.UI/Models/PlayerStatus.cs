using SampSharp.Entities;
using SampSharp.Entities.Extensions.UI;

namespace TestMode.UI;

// A view model which is a component: status.ui.json is shown for as long as a player has it.
[UiModel]
public sealed partial class PlayerStatus : Component
{
    [UiSample]
    public static PlayerStatus Sample()
    {
        return new PlayerStatus { Health = 75 };
    }

    public partial float Health { get; set; }
}

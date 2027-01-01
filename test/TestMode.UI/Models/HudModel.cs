using System.Globalization;
using System.Runtime.CompilerServices;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.Extensions.UI;
using SampSharp.Entities.Extensions.UI.Editor;

namespace TestMode.UI;

[UiModel]
public sealed partial class HudModel
{
    // The preview shows elements which are bound to the booleans.
    [UiSample]
    public static HudModel Sample()
    {
        return new HudModel { Time = "12:34:56", Health = 25, ShowWarning = true };
    }

    // What the buttons of the view files do.
    public Action<Player> Heal { get; } = player => player.Health = 100;

    public Action<UiInstance> Close { get; } = instance =>
    {
        instance.Player.CancelSelectTextDraw();
        instance.Close();
    };

    public bool LowHealth => Health < 30;

    public partial bool ShowWarning { get; set; }

    public partial string Time { get; set; } = string.Empty;

    public partial float Health { get; set; }
}

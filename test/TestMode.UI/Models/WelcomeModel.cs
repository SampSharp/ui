using SampSharp.Entities.SAMP;
using SampSharp.Entities.Extensions.UI;

namespace TestMode.UI;

// The model of menus/welcome.ui.json.
[UiModel]
public sealed class WelcomeModel(string name)
{
    [UiSample]
    public static WelcomeModel Sample()
    {
        return new WelcomeModel("Player");
    }

    public string Name => name;

    public Action<UiInstance> Close { get; } = instance =>
    {
        instance.Player.CancelSelectTextDraw();
        instance.Close();
    };
}

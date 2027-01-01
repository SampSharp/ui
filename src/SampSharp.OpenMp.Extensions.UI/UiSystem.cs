using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

internal sealed class UiSystem(UiService uiService, UiComponentViews components) : ITickingSystem
{
    public void Tick()
    {
        components.Update();
        uiService.Flush();
    }

    // The player is looked up from the component, so who owns it does not matter.
    [Event]
    public void OnComponentAdded(Component component)
    {
        components.Add(component);
    }

    [Event]
    public void OnComponentDestroying(Component component)
    {
        components.Remove(component);
    }

    [Event]
    public void OnPlayerClickTextDraw(Player player, TextDraw textDraw)
    {
        uiService.ClickShared(player, textDraw.Entity);
    }

    [Event]
    public void OnPlayerClickPlayerTextDraw(Player player, PlayerTextDraw textDraw)
    {
        uiService.Click(textDraw.Entity);
    }
}

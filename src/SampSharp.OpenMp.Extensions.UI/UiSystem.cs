namespace SampSharp.Entities.SAMP.UI;

internal sealed class UiSystem(UiService uiService, UiComponentViews components) : ITickingSystem
{
    public void Tick()
    {
        components.Update();
        uiService.Flush();
    }

    // SampSharp does not raise the component events yet; until it does, the views of components are not shown by themselves.
    // The player is looked up from the component, so who owns it does not matter.
    [Event]
    public void OnComponentAdded(Component component, Component _)
    {
        components.Add(component);
    }

    [Event]
    public void OnComponentDestroying(Component component, Component _)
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

namespace SampSharp.Entities.SAMP.UI;

internal sealed class UiSystem(UiService uiService, UiComponentViews components) : ITickingSystem
{
    public void Tick()
    {
        components.Update();
        uiService.Flush();
    }

    // SampSharp does not raise the component events yet; until it does, the views of components are not shown by themselves.
    [Event]
    public void OnComponentAdded(Component component, Player player)
    {
        components.Add(component, player);
    }

    [Event]
    public void OnComponentDestroying(Component component, Player player)
    {
        components.Remove(component);
    }

    [Event]
    public void OnPlayerClickPlayerTextDraw(Player player, PlayerTextDraw textDraw)
    {
        uiService.Click(textDraw.Entity);
    }

    [Event]
    public void OnPlayerDisconnect(Player player, DisconnectReason _)
    {
        uiService.Remove(player);
    }
}

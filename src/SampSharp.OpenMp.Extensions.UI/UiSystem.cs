namespace SampSharp.Entities.SAMP.UI;

internal sealed class UiSystem(UiService uiService, UiComponentViews components) : ITickingSystem
{
    public void Tick()
    {
        components.Update();
        uiService.Flush();
    }

    [Event]
    public void OnPlayerClickPlayerTextDraw(Player player, PlayerTextDraw textDraw)
    {
        uiService.Click(textDraw.Entity);
    }

    [Event]
    public void OnPlayerDisconnect(Player player, DisconnectReason _)
    {
        uiService.CloseAll(player);
    }
}

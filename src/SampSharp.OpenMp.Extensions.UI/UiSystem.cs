namespace SampSharp.Entities.SAMP.UI;

internal sealed class UiSystem(UiService uiService) : ITickingSystem
{
    public void Tick()
    {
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

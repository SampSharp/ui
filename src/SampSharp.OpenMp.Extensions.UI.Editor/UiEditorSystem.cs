namespace SampSharp.Entities.SAMP.UI.Editor;

internal sealed class UiEditorSystem(UiEditorService editor) : ITickingSystem
{
    public void Tick()
    {
        editor.Tick();
    }

    [Event]
    public void OnPlayerClickPlayerTextDraw(Player player, PlayerTextDraw textDraw)
    {
        editor.Find(player)?.Click(textDraw.Entity);
    }

    [Event]
    public void OnPlayerCancelPlayerTextDrawSelection(Player player)
    {
        editor.Find(player)?.CancelSelection();
    }

    [Event]
    public void OnPlayerCancelTextDrawSelection(Player player)
    {
        editor.Find(player)?.CancelSelection();
    }

    [Event]
    public void OnPlayerDisconnect(Player player, DisconnectReason _)
    {
        editor.Close(player);
    }
}

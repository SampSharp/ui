using Microsoft.Extensions.Logging;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.Extensions.UI;

namespace TestMode.UI;

// Experiment for the adjust mode of the UI editor: which keys arrive while a player is frozen, and how often?
public class UiKeysSystem(ILogger<UiKeysSystem> logger) : ITickingSystem
{
    private static readonly UiView<KeysModel> _view = UiView.Create<KeysModel>(ui => ui
        .Panel(new UiRect(200, 300, 240, 56), new Color(0, 0, 0, 180))
        .Text(new UiRect(205, 304, 230, 10), (Func<KeysModel, string>)(m => m.Mode))
        .Text(new UiRect(205, 318, 230, 10), (Func<KeysModel, string>)(m => $"Keys: {m.Keys}"))
        .Text(new UiRect(205, 332, 230, 10), (Func<KeysModel, string>)(m => $"Up/down: {m.UpDown}  Left/right: {m.LeftRight}"))
        .Text(new UiRect(205, 344, 230, 10), (Func<KeysModel, string>)(m => $"Changes: {m.Changes}")));

    private readonly Dictionary<Player, UiInstance<KeysModel>> _monitors = [];

    // "/uikeys" freezes the player, "/uikeys false" does not. Use the command again to stop.
    [PlayerCommand("uikeys")]
    public void Monitor(Player player, IUiService uiService, bool freeze = true)
    {
        if (_monitors.Remove(player, out var existing))
        {
            existing.Close();
            player.ToggleControllable(true);
            return;
        }

        _monitors[player] = uiService.Show(player, _view, new KeysModel { Mode = freeze ? "Frozen" : "Not frozen" });
        player.ToggleControllable(!freeze);
    }

    public void Tick()
    {
        foreach (var (player, instance) in _monitors.ToArray())
        {
            if (instance.IsClosed)
            {
                _monitors.Remove(player);
                continue;
            }

            player.GetKeys(out var keys, out var upDown, out var leftRight);

            var model = instance.Model;
            if (model.Keys == keys && model.UpDown == upDown && model.LeftRight == leftRight)
            {
                continue;
            }

            model.Keys = keys;
            model.UpDown = upDown;
            model.LeftRight = leftRight;
            model.Changes++;
            instance.Refresh();

            logger.LogInformation("{Mode} keys: {Keys}, up/down: {UpDown}, left/right: {LeftRight}", model.Mode, keys, upDown, leftRight);
        }
    }

    private sealed class KeysModel
    {
        public required string Mode { get; init; }
        public Keys Keys { get; set; }
        public int UpDown { get; set; }
        public int LeftRight { get; set; }
        public int Changes { get; set; }
    }
}

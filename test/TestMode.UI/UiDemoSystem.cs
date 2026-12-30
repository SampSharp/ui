using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.SAMP.UI;

namespace TestMode.UI;

public class UiDemoSystem : ISystem
{
    private static readonly UiView<HudModel> _hud = UiView.Create<HudModel>(ui => ui
        .Panel(new UiRect(495, 110, 120, 70), new Color(0, 0, 0, 160))
        .Text(new UiRect(500, 114, 110, 10), (Func<HudModel, string>)(m => m.Time))
        .Text(new UiRect(500, 128, 110, 10), (Func<HudModel, string>)(m => $"Health: {m.Health:0}"))
        .ProgressBar(new UiRect(500, 142, 110, 8), m => m.Health / 100, Color.Red, new Color(60, 0, 0))
        .Button(new UiRect(500, 156, 52, 18), "Heal", x => x.Model.Heal(x.Player), new Color(0, 110, 0))
        .Button(new UiRect(558, 156, 52, 18), "Close", x => x.Model.Close(x), new Color(110, 0, 0)));

    private readonly Dictionary<Player, UiInstance<HudModel>> _instances = [];

    [PlayerCommand("uidemo")]
    public void Demo(Player player, IUiService uiService)
    {
        Show(player, uiService, _hud);
    }

    // The file is read on each use, so it can be changed while the server is running.
    [PlayerCommand("uijson")]
    public void Json(Player player, IUiService uiService)
    {
        try
        {
            var path = Path.Combine(Path.GetDirectoryName(typeof(UiDemoSystem).Assembly.Location) ?? ".", "hud.ui.json");
            Show(player, uiService, UiView.Parse<HudModel>(File.ReadAllText(path)));
        }
        catch (Exception e) when (e is UiDocumentException or IOException)
        {
            player.SendClientMessage(Color.Red, e.Message);
        }
    }

    [Timer(500)]
    public void UpdateHuds()
    {
        foreach (var (player, instance) in _instances.ToArray())
        {
            if (instance.IsClosed)
            {
                _instances.Remove(player);
            }
            else
            {
                Update(instance);
            }
        }
    }

    private void Show(Player player, IUiService uiService, UiView<HudModel> view)
    {
        if (_instances.Remove(player, out var existing))
        {
            existing.Close();
        }

        var instance = uiService.Show(player, view, new HudModel());
        Update(instance);
        _instances[player] = instance;
        player.SelectTextDraw(Color.Yellow);
    }

    private static void Update(UiInstance<HudModel> instance)
    {
        instance.Model.Time = DateTime.Now.ToString("HH:mm:ss");
        instance.Model.Health = instance.Player.Health;
    }
}

public sealed class HudModel : UiViewModel
{
    private string _time = string.Empty;
    private float _health;

    public string Time
    {
        get => _time;
        set => SetProperty(ref _time, value);
    }

    public float Health
    {
        get => _health;
        set => SetProperty(ref _health, value);
    }

    public void Heal(Player player)
    {
        player.Health = 100;
    }

    public void Close(UiInstance instance)
    {
        instance.Player.CancelSelectTextDraw();
        instance.Close();
    }
}

using System.Globalization;
using System.Runtime.CompilerServices;
using SampSharp.Entities;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.SAMP.UI;
using SampSharp.Entities.SAMP.UI.Editor;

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
    private readonly HashSet<Player> _warnings = [];

    // Toggles HudModel.ShowWarning, to try out "visible".
    [PlayerCommand("uiwarning")]
    public void Warning(Player player)
    {
        var show = _warnings.Add(player) || !_warnings.Remove(player);

        if (_instances.TryGetValue(player, out var instance))
        {
            instance.Model.ShowWarning = show;
        }

        player.SendClientMessage(Color.White, $"ShowWarning is now {show}");
    }

    // Sets the health, to try out bindings.
    // The culture with which numbers and dates of views are formatted for this player, such as "nl-NL".
    [PlayerCommand("uiculture")]
    public void Culture(Player player, IUiService uiService, string name = "")
    {
        try
        {
            uiService.SetCulture(player, name.Length == 0 ? null : CultureInfo.GetCultureInfo(name));
            player.SendClientMessage(Color.White, $"UI culture: {uiService.GetCulture(player).DisplayName}");
        }
        catch (CultureNotFoundException)
        {
            player.SendClientMessage(Color.Red, $"Unknown culture \"{name}\".");
        }
    }

    [PlayerCommand("hp")]
    public void Health(Player player, float health)
    {
        player.Health = health;
        player.SendClientMessage(Color.White, $"Health is now {health}");
    }

    [PlayerCommand("uidemo")]
    public void Demo(Player player, IUiService uiService)
    {
        Show(player, uiService, _hud);
    }

    // The source file is read on each use, so it can be changed while the server is running.
    [PlayerCommand("uijson")]
    public void Json(Player player, IUiService uiService)
    {
        try
        {
            var path = HudPath();
            Show(player, uiService, UiView.Parse<HudModel>(File.ReadAllText(path)));
        }
        catch (Exception e) when (e is UiDocumentException or IOException)
        {
            player.SendClientMessage(Color.Red, e.Message);
        }
    }

    // The panels of the editor are view files, so they can be edited. Without a name the color picker opens.
    [PlayerCommand("uieditview")]
    public void EditView(Player player, IUiEditorService editor, string view = "colorpicker")
    {
        if (!EditorSamples.Views.Contains(view))
        {
            player.SendClientMessage(Color.Red, $"Use one of: {string.Join(", ", EditorSamples.Views)}");
            return;
        }

        try
        {
            EditorSamples.Open(editor, player, SourcePath($"../../src/SampSharp.OpenMp.Extensions.UI.Editor/Views/{view}.ui.json"), view);
        }
        catch (Exception e) when (e is UiDocumentException or IOException)
        {
            player.SendClientMessage(Color.Red, e.Message);
        }
    }

    // Every player of this test game mode may edit the HUD.
    [PlayerCommand("uiedit")]
    public void Edit(Player player, IUiEditorService editor)
    {
        if (_instances.Remove(player, out var existing))
        {
            existing.Close();
        }

        try
        {
            // The preview shows elements which are bound to the booleans.
            editor.Open(player, HudPath(), new HudModel { Time = "12:34:56", Health = 25, ShowWarning = true });
        }
        catch (Exception e) when (e is UiDocumentException or IOException)
        {
            player.SendClientMessage(Color.Red, e.Message);
        }
    }

    // Adding the component shows its view, destroying it closes the view.
    [PlayerCommand("uistatus")]
    public void Status(Player player)
    {
        if (player.GetComponent<PlayerStatus>() is { } status)
        {
            status.Destroy();
        }
        else
        {
            player.AddComponent<PlayerStatus>().Health = player.Health;
        }
    }

    [Timer(500)]
    public void UpdateStatus(IEntityManager entities)
    {
        foreach (var status in entities.GetComponents<PlayerStatus>())
        {
            if (status.GetComponent<Player>() is { } player)
            {
                status.Health = player.Health;
            }
        }
    }

    // The folders and views of this game mode. Every player of this test game mode may edit them.
    [PlayerCommand("uiviews")]
    public void Views(Player player, IUiEditorService editor)
    {
        editor.Browse(player);
    }

    // The only view of the model, so it needs no name.
    [PlayerCommand("uishop")]
    public void Shop(Player player, IUiService uiService)
    {
        Show(player, () => uiService.Show(player, new ShopModel()));
    }

    // A view by its name.
    [PlayerCommand("uiwelcome")]
    public void Welcome(Player player, IUiService uiService)
    {
        Show(player, () => uiService.Show(player, "menus/welcome", new WelcomeModel(player.Name)));
    }

    private static void Show(Player player, Action show)
    {
        try
        {
            show();
            player.SelectTextDraw(Color.Yellow);
        }
        catch (Exception e) when (e is UiDocumentException or IOException)
        {
            player.SendClientMessage(Color.Red, e.Message);
        }
    }

    [PlayerCommand("uieditshop")]
    public void EditShop(Player player, IUiEditorService editor)
    {
        try
        {
            editor.Open(player, SourcePath("views/shop.ui.json"), new ShopModel { Bought = 2 });
        }
        catch (Exception e) when (e is UiDocumentException or IOException)
        {
            player.SendClientMessage(Color.Red, e.Message);
        }
    }

    // The source files, so saved changes end up in the project.
    private static string HudPath()
    {
        return SourcePath("views/hud.ui.json");
    }

    private static string SourcePath(string file, [CallerFilePath] string source = "")
    {
        return Path.Combine(Path.GetDirectoryName(source)!, file);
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

        var instance = uiService.Show(player, view, new HudModel { ShowWarning = _warnings.Contains(player) });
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

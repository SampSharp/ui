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

    // The color picker of the editor is itself a view file, so it can be edited.
    [PlayerCommand("uieditpicker")]
    public void EditPicker(Player player, IUiEditorService editor)
    {
        try
        {
            editor.Open(player, SourcePath("../../src/SampSharp.OpenMp.Extensions.UI.Editor/Views/colorpicker.ui.json"),
                EditorSamples.ColorPicker());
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

    // A view with a list of components.
    [PlayerCommand("uishop")]
    public void Shop(Player player, IUiService uiService)
    {
        try
        {
            uiService.Show(player, UiView.Parse<ShopModel>(File.ReadAllText(SourcePath("shop.ui.json"))), new ShopModel());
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
            editor.Open(player, SourcePath("shop.ui.json"), new ShopModel { Bought = 2 });
        }
        catch (Exception e) when (e is UiDocumentException or IOException)
        {
            player.SendClientMessage(Color.Red, e.Message);
        }
    }

    // The source files, so saved changes end up in the project.
    private static string HudPath()
    {
        return SourcePath("hud.ui.json");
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

public sealed class HudModel : UiViewModel
{
    public bool LowHealth => Health < 30;

    public bool ShowWarning
    {
        get;
        set => SetProperty(ref field, value);
    }

    public string Time
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    public float Health
    {
        get;
        set => SetProperty(ref field, value);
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

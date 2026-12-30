# SampSharp UI

Declarative, data bound user interfaces built from player text draws.

A *view* describes the layout once, in rectangles on the virtual 640x448 screen. A *model* provides the values. Showing a view
creates the text draws for one player; when the model changes, only the changed text draws are sent again.

```csharp
context.UseEntities()
    .UsePlayerUi();
```

```csharp
public class HudModel : UiViewModel
{
    private float _health = 100;

    public float Health
    {
        get => _health;
        set => SetProperty(ref _health, value);
    }
}

private static readonly UiView<HudModel> Hud = UiView.Create<HudModel>(ui => ui
    .Panel(new UiRect(500, 100, 120, 40), new Color(0, 0, 0, 160))
    .Text(new UiRect(505, 104, 110, 10), (Func<HudModel, string>)(m => $"Health: {m.Health:0}"))
    .ProgressBar(new UiRect(505, 120, 110, 8), m => m.Health / 100, Color.Red, new Color(60, 0, 0)));

var instance = uiService.Show(player, Hud, new HudModel());
instance.Model.Health = 50; // shown on the next server tick
instance.Close();
```

Models which do not implement `INotifyPropertyChanged` are shown again by calling `instance.Refresh()`.
Buttons can be clicked while the player is selecting text draws (`player.SelectTextDraw(color)`).

A player can have at most 256 player text draws. A panel or line of text uses one, a button or progress bar two.

## View files

A view can also be loaded from a `*.ui.json` file with `UiView.Parse<HudModel>(File.ReadAllText(path))`. Texts may contain
properties of the model (`"Health: {Health:0}"`), `click` names a public method of the model which has no parameters or one
`Player` or `UiInstance` parameter. See `test/TestMode.UI/hud.ui.json` for an example. Names are checked when
the file is loaded.

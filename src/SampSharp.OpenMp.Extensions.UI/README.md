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
    public float Health
    {
        get;
        set => SetProperty(ref field, value);
    } = 100;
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

In code, `Sprite` shows a sprite such as `LD_BEAT:chit`, and `PreviewModel` shows an object, skin or vehicle. In a view
file these are:

```json
{"type":"sprite","rect":[295,180,40,50],"sprite":"LD_BEAT:chit"},
{"type":"previewModel","rect":[270,170,100,100],"model":"411","rotation":[0,0,45],"zoom":1,"vehicleColors":[3,3],"background":"#00000080"}
```

The model can also be a binding, such as `"{Vehicle}"`.

A player can have at most 256 player text draws. A panel, line of text, sprite or preview uses one, a button or progress bar
two.

## View files

A view can also be loaded from a `*.ui.json` file with `UiView.Parse<HudModel>(File.ReadAllText(path))`. Texts may contain
properties of the model (`"Health: {Health:0}"`), `click` names a public method of the model which has no parameters or one
`Player` or `UiInstance` parameter. See `test/TestMode.UI/hud.ui.json` for an example. Names are checked when
the file is loaded.

In code, `UiTextStyle.BoxColor` puts a box behind a text; in a view file this is `"box":"#00000080"`. The box is as high as
the lines of the text, which follows the letter height (`height`) rather than the height of the rectangle.

Each of the four values of `rect` is a number, or a binding to a numeric property such as `[10,20,"{BarWidth}",12]`.

Texts and buttons also take these optional values:

| View file | `UiTextStyle` | When omitted |
| --- | --- | --- |
| `letterWidth` | `LetterWidth` | follows the letter height; the same value as `height` has the same result |
| `outlineColor` | `OutlineColor` | black; also the color of the shadow |
| `proportional` | `Proportional` | the default of a text draw |

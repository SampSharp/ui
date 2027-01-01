# SampSharp UI

Declarative, data bound user interfaces built from player text draws.

A *view* describes the layout once, in rectangles on the virtual 640x448 screen. A *model* provides the values. Showing a view
creates the text draws for one player; when the model changes, only the changed text draws are sent again.

```csharp
context.UseEntities()
    .UsePlayerUi();
```

```csharp
[UiModel]
public partial class HudModel
{
    // Implemented by the source generator of this package.
    public partial float Health { get; set; } = 100;
}

private static readonly UiView<HudModel> Hud = UiView.Create<HudModel>(ui => ui
    .Panel(new UiRect(500, 100, 120, 40), new Color(0, 0, 0, 160))
    .Text(new UiRect(505, 104, 110, 10), (Func<HudModel, string>)(m => $"Health: {m.Health:0}"))
    .ProgressBar(new UiRect(505, 120, 110, 8), m => m.Health / 100, Color.Red, new Color(60, 0, 0)));

var instance = uiService.Show(player, Hud, new HudModel());
instance.Model.Health = 50; // shown on the next server tick
instance.Close();
```

### Changes of a model

A model needs no base class. In a partial class with `[UiModel]`, or `[UiObservable]` for models which are not a view
model, a source generator implements the partial properties which have a setter, so that setting one shows the change.
By hand this is `this.SetProperty(ref _field, value)`, or `this.NotifyChanged()` after changing something else. Models
which implement `INotifyPropertyChanged` are followed too; anything else is shown again with `instance.Refresh()`.

### Culture

Views are formatted with `uiService.Culture`, which is the invariant culture unless you change it. A player can have a
culture of their own; with `null` they follow the global one again:

```csharp
uiService.Culture = CultureInfo.GetCultureInfo("en-GB");
uiService.SetCulture(player, CultureInfo.GetCultureInfo("nl-NL")); // "1,5" for this player
uiService.SetCulture(player, null);
```

The culture is the current culture while a view is rendered, so it applies to the formats of view files, to the code of
views and to properties of the model.

### Models which are components

A view model can be a `Component`. Adding it to a player shows its view from the [view store](#view-models-and-the-view-store),
and destroying it closes the view. This needs the `OnComponentAdded` and `OnComponentDestroying` events, which SampSharp
does not raise yet; until it does, show such a view by code:

```csharp
[UiModel]
public sealed partial class PlayerStatus : Component
{
    public partial float Health { get; set; }
}

player.AddComponent<PlayerStatus>().Health = player.Health; // shown on the next server tick
player.GetComponent<PlayerStatus>()?.Destroy();
```

The component can also be on an entity below the player, so that a player can have several of the same view. The entity
has to be made with the player or one of its descendants as parent; SampSharp cannot move it there later:

```csharp
var bar = entityManager.AddComponent<PlayerStatus>(EntityId.NewEntityId(), player.Entity);
```

The text draws of a view are children of an entity of their own, below the entity of the component. Destroying that
entity, one above it or the player removes the view.

If there are several views of the model, give the name: `[UiModel("hud/status")]`. With `AutoShow = false` it is only
shown by code.

Buttons can be clicked while the player is selecting text draws (`player.SelectTextDraw(color)`).

In code, `Sprite` shows a sprite such as `LD_BEAT:chit`, and `PreviewModel` shows an object, skin or vehicle. In a view
file these are:

```json
{"type":"sprite","rect":[295,180,40,50],"sprite":"LD_BEAT:chit"},
{"type":"previewModel","rect":[270,170,100,100],"model":"411","rotation":[0,0,45],"zoom":1,"vehicleColors":[3,3],"background":"#00000080"}
```

The model can also be a binding, such as `"{Vehicle}"`.

A progress bar fills to the right, and has a black border and a darker background, like the bars in the statistics of the game. In code that is
set with a `UiProgressBarStyle`, in a view file with `direction` (`Right`, `Left`, `Up` or `Down`), `border` (`[2, 2]`,
or `[0, 0]` for none), `borderColor` and `background`. In a view file `value` is a number or a `{Property}`, and `max` is
100 unless it is given.

A player can have at most 256 player text draws. A visible panel, line of text, sprite or preview uses one, a button two
and a progress bar up to three. Hidden elements use none: all views of a player share the text draws, which are taken and
given back as elements appear and disappear. When a player has none left, showing or refreshing a view throws an
`InvalidOperationException`.

## Shared views

`CreateShared` makes a view with one model for a number of players, such as a scoreboard. Nobody sees it until they are
added:

```csharp
var board = uiService.CreateShared("scoreboard", new ScoreboardModel());
board.Add(player);
board.Remove(player);
board.Close();
```

1. Its elements are global text draws, which all players see the same. A change of the model is shown to all of them.
2. An element with `"personal": true`, or in code within `ui.Personal(...)`, is a player text draw: each player has their
   own.
3. An element which shows a component of the player, such as `{Score.Points}`, is personal by itself. The component has a
   name which no other component has. A player without it sees nothing there.
4. Personal elements are drawn on top of the shared ones, so what lies on top of a personal element is personal too.
   You only need `"personal": true` for an element which differs per player for another reason.

Buttons work as in other views: the handler receives the instance of the player who clicked, or the component of that
player. The shared elements use the global text draws of the server, of which there are 2048.

## Closing

`Close` removes a view. Its `Closed` event tells when a view is gone, also when that is because the player left:

```csharp
var shop = uiService.Show(player, new ShopModel());
shop.Closed += (_, _) => player.CancelSelectTextDraw();
```

## Components and lists

A view can contain other views. A component has its own model and coordinates relative to its own origin; `Repeat` shows one
for each item of a list, and `Slot` shows a view which is chosen while running.

```csharp
private static readonly UiView<Item> Row = UiView.Create<Item>(ui => ui
    .Button(new UiRect(0, 0, 100, 14), ui.Bind(x => x.Name), x => x.Model.Select(), Color.Blue));

private static readonly UiView<Shop> Shop = UiView.Create<Shop>(ui => ui
    .Repeat(8, Row, x => x.Page, i => new Vector2(20, 100 + i * 16)));
```

- `ui.Bind` binds any value, including the rectangle of an element.
- A list has a fixed number of slots. Unused slots are hidden and use no text draws.
- A click in a component calls it with a `UiInstance` of the model of the component.
- Changes of the model of a component are shown like those of the model of the view.
- `Panel`, `Sprite` and `PreviewModel` take a `click` to become clickable, and like buttons an `enabled`.

## View models and the view store

A game mode can keep its views in a store, and then shows a view by its model. Mark the model with `[UiModel]`; the view
models of the entry assembly are found automatically (add others with `AddUiModelsInAssembly`).

```csharp
services.AddUiViewFiles(directoryOfTheViews);
```

```csharp
[UiModel]
public sealed class ShopModel : UiViewModel
{
    // The example data which the editor shows. Without it the editor shows placeholders.
    [UiSample]
    public static ShopModel Sample() => new() { Bought = 2 };
}
```

```csharp
uiService.Show(player, new ShopModel());                       // the only view of ShopModel
uiService.Show(player, "shops/weapons", new ShopModel());      // a view by its name
```

The `model` of a view file decides which model it belongs to. A view is named by its path without `.ui.json`, such as
`shops/weapons`; names consist of letters, digits, spaces, `_`, `-` and `/`. `AddUiViewFiles` reads the files from a
directory. To keep views elsewhere, such as in a database, register an `IUiViewStore` of your own. It is synchronous and
called on the server thread. Outside the `Development` environment views are cached.

Views can also be embedded in an assembly, so there are no files to deploy. These can only be read:

```xml
<EmbeddedResource Include="Views/**/*.ui.json" LogicalName="%(RecursiveDir)%(Filename)%(Extension)" />
```

```csharp
services.AddUiViewResources(typeof(Startup).Assembly);
```

Several stores can be added. A view is read from the first one which has it, so files which are added before the resources
replace the embedded views:

```csharp
services.AddUiViewFiles(directoryOfTheViews);
services.AddUiViewResources(typeof(Startup).Assembly);
```

## View files

A view can also be loaded from a `*.ui.json` file with `UiView.Parse<HudModel>(File.ReadAllText(path))`. Texts may contain
properties of the model (`"Health: {Health:0}"`), `click` names a property of the model which holds what happens: an `Action`,
`Action<UiInstance>` or an action of a component of the player, such as `Action<Player>` or `Action<PlayerScore>`: it
receives the component of the player who clicked, and the click is ignored with a warning if the player has none. While it is `null` the element cannot be clicked. See `test/TestMode.UI/views/hud.ui.json` for an example. Names are checked when
the file is loaded.

In code, `UiTextStyle.BoxColor` puts a box behind a text; in a view file this is `"box":"#00000080"`. The box is as high as
the lines of the text, which follows the letter height (`height`) rather than the height of the rectangle.

The game draws translucent sprites which follow a text draw with a box as opaque ones. To prevent that, the library adds an
empty text draw after each run of text draws with a box, so a box costs one extra text draw unless the next one has a box
too.

A button uses two text draws: its background and its caption. With `"compact": true`, or `CompactButton` in code, it uses
one: the caption with a box. With the extra text draw of a box this only saves text draws for buttons which follow each
other. Its size and clickable area are less exact, and the height of the letters follows from the height of the button.

A view file can have `components`, which elements of the type `include` or `repeat` show:

```json
{
  "elements": [
    {"type":"repeat","rect":[230,144,88,24],"component":"item","source":"{Items}","count":6,"columns":2}
  ],
  "components": {
    "item": {"elements": [ {"type":"button","rect":[0,0,82,18],"background":"#1B5E20","caption":"{Name}","click":"Buy"} ]}
  }
}
```

- The elements of a component bind to the model in `source`, and have coordinates relative to the position of `rect`.
- `include` shows one component; without `source` it uses the model of the view.
- `repeat` shows one for each item of the list in `source`, at most `count` of them, in a grid of `columns` wide. The
  width and height of `rect` are the size of a cell. Replace the list or call `Refresh` after changing its items.

`click` names a property of the model which holds what happens: an `Action`, an `Action<UiInstance>` or an action of a
component of the player.
While it is `null` the element cannot be clicked. Buttons need it; panels, sprites and preview models become clickable with
it. `enabled` binds a boolean which also turns the click off, and the `color` of a button is that of its caption.

A component can have parameters, with defaults. Its elements use them as `{$name}` in texts, colours, sprites, models and
click actions, and each `include` or `repeat` element gives the values which differ:

```json
{
  "elements": [
    {"type":"include","rect":[10,10,60,16],"component":"button","parameters":{"caption":"Cancel"}}
  ],
  "components": {
    "button": {
      "parameters": {"caption":"OK"},
      "elements": [ {"type":"button","rect":[0,0,60,16],"caption":"{$caption}","click":"Close"} ]
    }
  }
}
```

A binding in a parameter refers to the model of the component.

### Components in their own file

A component which several views use can be a view file of its own, without a `model`: the `parameters` and `elements`
of the component. `component` is then the name of the view:

```json
{
  "parameters": {"caption":"OK"},
  "elements": [ {"type":"button","rect":[0,0,60,16],"caption":"{$caption}","click":"Close"} ]
}
```

```json
{"type":"include","rect":[10,10,60,16],"component":"shared/button"}
```

The file is looked up in the view stores, and its bindings are checked against the model of each view which uses it. A
component of the view itself takes precedence over a file with the same name. Such a file cannot have `components`, but
can show other component files. `UiView.Parse` has no store, so it cannot show them.

Each of the four values of `rect` is a number, or a binding to a numeric property such as `[10,20,"{BarWidth}",12]`.

Texts and buttons also take these optional values:

| View file | `UiTextStyle` | When omitted |
| --- | --- | --- |
| `letterWidth` | `LetterWidth` | follows the letter height; the same value as `height` has the same result |
| `outlineColor` | `OutlineColor` | black; also the color of the shadow |
| `proportional` | `Proportional` | the default of a text draw |

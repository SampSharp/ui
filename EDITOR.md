# UI editor design

Status: the loader (`UiView.Parse`) and the key experiment (`/uikeys` in the test game mode) exist, the editor does not. The editor runs in game, so that what is edited is exactly what players see.

## Parts

| Part | Task |
|---|---|
| `*.ui.json` | the layout; the only source of truth, so the editor can always open it again |
| Loader (runtime library) | builds a view from the file, binding by property name |
| `SampSharp.OpenMp.Extensions.UI.Editor` | a package with the in-game editor, for development servers |
| Source generator (later) | turns the file into a `UiView<TModel>` with compile time checked bindings |

The editor needs views which are data, so the loader comes first. It renders through the same code as handwritten views.

```json
{
  "model": "MyGameMode.HudModel",
  "elements": [
    { "type": "panel", "rect": [495, 110, 120, 70], "color": "#000000A0" },
    { "type": "text", "rect": [500, 128, 110, 10], "text": "Health: {Health:0}" },
    { "type": "progressBar", "rect": [500, 142, 110, 8], "value": "{Health}", "max": 100, "fill": "#FF0000", "background": "#3C0000" },
    { "type": "button", "rect": [500, 156, 52, 18], "caption": "Heal", "click": "Heal", "background": "#006E00" }
  ]
}
```

## Controls

A client can click selectable text draws, but the server does not receive the mouse position, so dragging is not
possible. The editor has two modes:

| Mode | Controls |
|---|---|
| Cursor (text draw selection) | click an element to select it, click the toolbar, Esc leaves the cursor |
| Adjust (player frozen) | movement keys move or resize the selected element, sprint for larger steps, a key returns to the cursor |

Text, colours, bindings and exact positions are entered in dialogs. As the editor runs in the game mode, the dialog for a
binding can list the properties of the model, and a sample model can fill the preview.

## Constraints

- Editor and edited view share the limit of 256 player text draws. Show the count.
- A text is not clickable itself; the editor puts a selectable sprite under each element.
- The file is written by the server. It needs the path of the source file, not the copy in the build output.
- Only enabled in the development environment and for players which the game mode allows.

## To try first

Which keys arrive, and how often, while a player is frozen. The adjust mode depends on it; spectating is the fallback.

## Order of work

1. Verify the metrics of the runtime library in game, as the outline of a selected element relies on them.
2. Key input experiment.
3. File format and loader.
4. Editor: select, move, resize, properties, add, delete, save.
5. Source generator.

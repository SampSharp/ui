# UI library design

## Goal

Make text draws manageable: no manual letter sizes, alignment quirks, click boxes or update bookkeeping.

## Packages

1. `SampSharp.OpenMp.Extensions.UI`: runtime helpers (proof of concept).
2. UI editor (later): an in-game editor, see [EDITOR.md](EDITOR.md).

## Model-view-binding

| MVVM | Here |
|---|---|
| View | `UiView<TModel>`: immutable, shared by all players |
| View model | any class; `UiViewModel` / `INotifyPropertyChanged` updates automatically |
| Binding | `Func<TModel, TValue>` |
| Command | click callback which receives the `UiInstance<TModel>` |

Bindings are one-way. The view is compiled C#, so a renamed property is a compile error.

## Rendering

Each element produces a fixed number of primitives (one text draw each). An update renders all primitives, compares them
with the previous ones and only applies the differences. Changes of a model are collected until the next server tick.

Rectangles are drawn with the `LD_SPAC:white` sprite instead of text draw boxes, as a sprite has an exact size and click
area. Clients draw by ID, so the text draws of an instance are sorted by ID before they are used.

## Verified in game

With the demo HUD: the letter size, left aligned text, centred captions, the layering of buttons and clicking a button.

Not verified yet: right aligned text, and the drawing order between several views shown at once, as freed IDs can put a
new view below an older one.

## Open questions

- Layout containers (stack, grid, anchoring) instead of absolute rectangles.
- Lists bound to a collection, with paging, within the limit of 256 text draws.
- Model previews and other sprites as elements.
- Global text draws for views which are identical for everyone.
- The editor: see [EDITOR.md](EDITOR.md).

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

## Composition

A view can contain other views. This is how components and lists work, and what the editor is built with.

| Feature | Use |
|---|---|
| `Include` | a component: a view with its own model, placed at an offset |
| `Repeat` | a list: one component per item, for a fixed number of slots |
| `Slot` | content which is chosen while running: any view and model, for at most a number of text draws |
| `Bind` | binds a value, including the rectangle, without a cast |

- `Include` and `Repeat` are `Slot`s. A slot has a fixed number of text draws, so primitives keep their index and drawing
  order; unused ones are hidden. Paging is up to the model.
- A component uses coordinates relative to its own origin.
- Clicking an element of a component calls it with a `UiInstance` of the model of the component. Closing or refreshing that
  instance affects the whole view.
- A change of the model of a component updates the view, like a change of the model of the view.

## The editor as a user of the library

Every part of the editor is a view: the edited view is a slot which is not interactive, with the toolbar or a panel in a slot
on top of it. Buttons, the outline and the cells of the pickers are components.

Next steps, not built yet:

1. Editing the elements of a component in the editor, and adding `include` and `repeat` elements. The editor shows,
   moves and changes such elements, but a new one is added to the file by hand.
2. The panels of the editor as `*.ui.json` files, so the editor can edit itself.

## Open questions

- Layout containers (stack, grid, anchoring) instead of absolute rectangles.
- Global text draws for views which are identical for everyone.
- The editor: see [EDITOR.md](EDITOR.md).

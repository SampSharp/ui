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
| View model | any class, such as a component; partial properties or `SetProperty` update automatically |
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

1. Sharing components between view files.
2. The outline and the clickable areas over the edited view are still code, as their number follows the elements. The
   panels and the toolbar are the view files in `Views`.

## Views and their models

A view file names its model, so a store can list which views there are of a model. View models are found like systems, by
scanning for `[UiModel]`, and provide their own example data with `[UiSample]`.

The store is an interface so that views can be kept somewhere else than in files. It is synchronous, which keeps showing a
view and the editor simple, but a database implementation blocks the server thread; an implementation can keep a copy in
memory.

Click actions are `Action` properties rather than methods, so a model decides when an element can be clicked (a `null`
action) and the file only binds a property.

## Change detection and components

Models have no base class, so that they can be a `Component`. Changes are reported with extension methods, which a source
generator calls in the partial properties of models; the generator is part of the library package.

The ECS has no event for a component which is added, so the components of view models are looked up every tick.

## Open questions

- Layout containers (stack, grid, anchoring) instead of absolute rectangles.
- Global text draws for views which are identical for everyone.
- The editor: see [EDITOR.md](EDITOR.md).

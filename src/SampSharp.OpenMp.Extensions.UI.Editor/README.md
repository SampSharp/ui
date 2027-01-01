# SampSharp UI editor

An in-game editor for the `*.ui.json` files of `SampSharp.OpenMp.Extensions.UI`. It is a proof of concept for development
servers: it writes files on the server.

```csharp
context.UseEntities()
    .UsePlayerUiEditor();
```

```csharp
[PlayerCommand("uiedit")]
public void Edit(Player player, IUiEditorService editor)
{
    // Only allow this for players who may change the game mode.
    editor.Open(player, pathOfTheSourceFile, new HudModel());
}
```

The sample model provides the values which are shown while editing; opening the editor shows them as JSON in the chat.

### Browsing the views

With a view store (see the [library](../SampSharp.OpenMp.Extensions.UI/README.md#view-models-and-the-view-store)) the
player can browse the folders and views, and the editor takes the sample data of the model by itself:

```csharp
editor.Browse(player);                 // folders and views; "New view" asks for the model and a name
editor.Open(player, "shops/weapons");  // one view
```

A model without a `[UiSample]` method is created as it is, and the editor shows placeholders: the name of the property for
an empty text, a white rectangle for an unknown color or sprite, three items for an empty list, and every element, also
those which `visible` would hide.

Choosing a view offers `Edit`, `Move/rename` and `Delete`. A view which is only in a read-only store can be opened to
look at, without saving, moving or deleting it. A change of a view which is also in a read-only store is written to a store
which takes precedence, and deleting that copy brings the other version back. Closing a view which was opened from the browser returns to it. A new view is written when it is created, and its name is a path: relative to the folder, from the root with `/`, up with
`..`. Folders exist only as long as there are views in them.

| Mode | Controls |
|---|---|
| Cursor | Click an element to select it, or a button of the toolbar. `<` and `>` select elements which are hard to click. Esc adjusts |
| Adjust (frozen) | Movement keys move the selection, with walk they resize it, with jump they change the letter size of a text or button, with sprint in steps of 10, with crouch in steps of 0.1. Enter returns to the cursor |

`Edit` changes texts, colours, bindings and the exact position, and for an `include` or `repeat` element opens its
component with `Edit component`; `Back` returns. `Edit`, `Make component` moves another element into a new component, shown once or for each item of a list. A new component can be kept in the view or in a file of its own, and `Move component to file` does the latter for an existing one. Other views then find it under `Add`. `Edit shared component` changes the file, which `Save` writes together with the view. The browser shows these files as `component`; it does not move or delete one which is in use. `Add` makes what a component needs and the model lacks a parameter, which is left empty until you choose a value with `Edit`; a button without a click action cannot be clicked. `Edit`, `Inline` replaces an included component by a copy of its elements. In a component `Edit`, `Use parameter`
turns a value into a parameter, which each use can then change. `Add` and `Delete` add and remove elements, also of the components in the file, and `Add` removes unused components, `Copy` duplicates the selected one 10 to the right and down, `Undo` and `Redo` step through the changes of the session, `Save` writes, after a confirmation, the
file. The editor works in the `Development` environment only, unless `AllowOutsideDevelopment` is set. Comments in the file
are not preserved.

`Adjust` shows buttons which move or resize the selected element, or change the size of its letters; `Step` switches between 1, 10 and 0.1, and `Keys` uses the
movement keys instead. Adjusting a value which is bound to the model asks for confirmation, as it replaces the binding.

The rotation and zoom of a model preview are changed with buttons (`rotation` or `zoom`).

A sprite or model is found by searching (`Search`) and picked from pages of previews, or typed (`Custom value`).
The model search knows vehicles, weapons and skins; objects are typed by their ID.

A color is picked from a grid of swatches or the recently used colors, which shows a preview until `Confirm` applies it; `Custom` asks for a value or a binding, and `None`
removes an optional color. The recent colors are kept while the server runs.

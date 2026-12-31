# Changelog

## Unreleased

First version.

- Views with panels, texts, progress bars and buttons, bound to a model.
- Only changed text draws are sent again.
- Views can be loaded from `*.ui.json` files.
- First version of the in-game editor.
- Views can contain other views: components, lists and content which is chosen while running. The editor is built with them, its panels and toolbar from view files which it can edit itself.
- View files can have components with parameters, shown once or for each item of a list.
- Click actions of view files are properties of the model: an `Action`, `Action<Player>` or `Action<UiInstance>`.
- View models are marked with `[UiModel]`; a view store (files, or your own) lets code show a view by its model or name.
- Models need no base class, so they can be components; a component of a player shows its view by itself.
- A source generator implements the partial properties of models.
- Views are formatted with a global culture (invariant by default) or one of the player.
- The editor lists the properties of an element in a table, with colors written in their color.
- Opening a view in the editor shows the sample data as JSON in the chat.
- Adjust can change the letter size of texts and buttons, with buttons or with jump and the movement keys.
- Progress bars can fill in four directions and have a border and a dimmed background by default; in view files `max` is 100 by default.
- The toolbar groups its buttons by what they work on and shows the name of the view.
- Several view stores can be used, the first one added taking precedence, and views can be embedded resources, which are read-only.
- The `value` of a progress bar in a view file can be a number.
- Views can be moved, renamed and deleted in the browser; the name of a view can be given as a path.
- The options of the Edit menu are in alphabetical order.
- The editor has a browser of the folders and views, in which new views can be created.
- Views of models without example data are shown in the editor with placeholders.

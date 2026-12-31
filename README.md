# SampSharp UI extensions

User interfaces for [SampSharp](https://github.com/ikkentim/SampSharp) game modes on open.mp. Describe a view once, bind it
to a model, and only the text draws which change are sent to the player.

This is a proof of concept. No packages have been released yet.

| Package | Contents |
|---|---|
| `SampSharp.OpenMp.Extensions.UI` | Views, data binding, panels, texts, progress bars, buttons, sprites, model previews and `*.ui.json` files, see its [README](src/SampSharp.OpenMp.Extensions.UI/README.md) |
| `SampSharp.OpenMp.Extensions.UI.Editor` | An in-game editor for `*.ui.json` files, see its [README](src/SampSharp.OpenMp.Extensions.UI.Editor/README.md) |

The design is in [DESIGN.md](DESIGN.md) and [EDITOR.md](EDITOR.md).

## Trying it

```
dotnet run --project test/TestMode.UI
```

Connect to 127.0.0.1:7777 and use `/uidemo`, `/uijson`, `/uikeys`, `/uiedit`, `/uishop`, `/uieditshop`, `/uieditview`, `/uistatus` (a view shown by a component), `/uiculture nl-NL`, `/uiviews` (browse the views in `test/TestMode.UI/views`) or `/uiwelcome`.

## Building

```
./build.sh build|test|publish|clean
```

Use `build.cmd` on Windows. Requires the .NET SDK 10.

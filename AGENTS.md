# SampSharp UI: guide for AI agents

## Rules

- Never commit or push directly to `main`; work on a feature branch.
- Never create or push tags unprompted.
- Reference SampSharp with `PackageReference` (version in `Directory.Packages.props`), never with `ProjectReference`.

## Structure

- `src/SampSharp.OpenMp.Extensions.UI`:
  - `UiView` and `UiViewBuilder` define views; `UiPrimitive` translates rectangles into text draw properties.
  - `UiContent` and `UiFrame` are how views contain other views.
  - `UiModelExtensions` reports changes of models; `UiComponentViews` shows the views of model components; `IUiViewStore` and
    `UiViewLibrary` keep views.
  - `UiInstance` compares rendered primitives and applies the differences; `UiService` and `UiSystem` manage them.
  - `UiDocument`, `UiDocumentLoader` and `UiBindings` load `*.ui.json` files.
- `src/SampSharp.OpenMp.Extensions.UI.Generators`: the source generator for partial properties, shipped in the library package.
- `src/SampSharp.OpenMp.Extensions.UI.Editor`: `EditorSession` is the editor of one player (partial: input in `EditorSession.cs`, the other
  files per part of the screen), `EditorViews` the layout of everything it shows, built with the library itself (and `Views/*.ui.json`), and `EditorDocument`
  the file being edited.
- `test/<project>.Tests`: xUnit v3 and Shouldly.
- `test/TestMode.UI`: a game mode to try the views with a client.

## Text draws

- Keep text draw calls behind `IUiSurface`, so views can be tested without a server.
- Unit tests cannot show how a client renders; `DESIGN.md` lists what was verified in game.

## Code conventions

- `.editorconfig` is authoritative. Namespace `SampSharp.Entities.SAMP.UI`.
- Name tests `<subject>_should_<scenario>`.

## Building and testing

```
dotnet test SampSharp.UI.slnx
```

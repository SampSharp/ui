# SampSharp UI: guide for AI agents

## Rules

- Never commit or push directly to `main`; work on a feature branch.
- Never create or push tags unprompted.
- Reference SampSharp with `PackageReference` (version in `Directory.Packages.props`), never with `ProjectReference`.

## Structure

Both libraries keep one type per file, in folders by subject. The namespace does not follow the folders.

- `src/SampSharp.OpenMp.Extensions.UI`: the service, system and registration in the root, and:
  - `Views`: `UiView` and `UiViewBuilder` define views; `UiContent` is how views contain other views.
  - `Instances`: `UiRenderer` compares rendered primitives and applies the differences; `UiInstance` and
    `UiSharedInstance` are what a game mode holds.
  - `Rendering`: `UiPrimitive` translates rectangles into text draw properties; `IUiSurface` draws them.
  - `Documents`: `UiDocument`, `UiDocumentLoader` and `UiBindings` load `*.ui.json` files.
  - `Models`: `UiModelExtensions` reports changes of models; `UiComponentViews` shows the views of model components.
  - `Store`: `IUiViewStore` and `UiViewLibrary` keep views.
- `src/SampSharp.OpenMp.Extensions.UI.Generators`: the source generator for partial properties, shipped in the library package.
- `src/SampSharp.OpenMp.Extensions.UI.Editor`: the service and its registration in the root, and:
  - `Session`: `EditorSession` is the editor of one player (partial: input in `EditorSession.cs`, the other files per part of
    the screen).
  - `Views` and `ViewModels`: `EditorViews` is the layout of everything the editor shows, built with the library itself (and
    `Views/*.ui.json`).
  - `Document`: `EditorDocument` is the file being edited (partial: elements, properties, JSON).
  - `Browser` and `Catalogs`: the view browser, and the sprites and models to pick from.
- `test/<project>.Tests`: xUnit v3 and Shouldly.
- `test/TestMode.UI`: a game mode to try the views with a client.

## Text draws

- Keep text draw calls behind `IUiSurface`, so views can be tested without a server.
- Unit tests cannot show how a client renders, so try changes of the drawing in game. Verified there: player text draws
  are drawn above global ones, and among player text draws the ID decides the order, not when they are shown.

## Code conventions

- `.editorconfig` is authoritative. Namespace `SampSharp.Entities.Extensions.UI`.
- Name tests `<subject>_should_<scenario>`.

## Building and testing

```
dotnet test SampSharp.UI.slnx
```

using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Tests;

public sealed class UiComponentFileTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly UiFileViewStore _store;
    private readonly UiViewLibrary _library;

    public UiComponentFileTests()
    {
        _store = new UiFileViewStore(_directory);
        _library = new UiViewLibrary([_store]);
        _store.Write("shared/label",
            """{ "parameters": { "text": "default" }, "elements": [ { "type": "text", "rect": [1, 2, 50, 10], "text": "{$text} {Name}" } ] }""");
    }

    public void Dispose()
    {
        Directory.Delete(_directory, true);
    }

    [Fact]
    public void Get_should_show_components_of_files()
    {
        // Through a component of the view and through another file.
        _store.Write("shared/box", """{ "elements": [ { "type": "include", "rect": [0, 0, 50, 10], "component": "shared/label" } ] }""");
        _store.Write("main", """
            {
              "elements": [
                { "type": "include", "rect": [10, 20, 50, 10], "component": "shared/box" },
                { "type": "include", "rect": [10, 40, 50, 10], "component": "local" }
              ],
              "components": {
                "local": { "elements": [ { "type": "include", "rect": [0, 0, 50, 10], "component": "shared/label", "parameters": { "text": "Hi" } } ] }
              }
            }
            """);

        var result = _library.Get<Model>("main").Render(new Model());

        result.Select(x => x.Text).ShouldBe(["default Tim", "Hi Tim"]);
    }

    [Fact]
    public void Get_should_prefer_the_component_of_the_view()
    {
        _store.Write("main", """
            {
              "elements": [ { "type": "include", "rect": [0, 0, 50, 10], "component": "shared/label" } ],
              "components": { "shared/label": { "elements": [ { "type": "text", "rect": [0, 0, 50, 10], "text": "own" } ] } }
            }
            """);

        _library.Get<Model>("main").Render(new Model())[0].Text.ShouldBe("own");
        _library.UsersOf("shared/label").ShouldBeEmpty();
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("../outside")]
    [InlineData("other")]
    [InlineData("loop")]
    public void Get_should_refuse_a_component_which_cannot_be_shown(string component)
    {
        _store.Write("other", """{ "model": "X", "elements": [] }""");
        _store.Write("loop", """{ "elements": [ { "type": "include", "rect": [0, 0, 50, 10], "component": "loop" } ] }""");
        _store.Write("main", $$"""{ "elements": [ { "type": "include", "rect": [0, 0, 50, 10], "component": "{{component}}" } ] }""");

        Should.Throw<UiDocumentException>(() => _library.Get<Model>("main"));
    }

    [Fact]
    public void ComponentFiles_should_leave_out_the_views()
    {
        _store.Write("main", $$"""{ "model": "{{typeof(Model).FullName}}", "elements": [] }""");
        _store.Write("user", """{ "elements": [ { "type": "include", "rect": [0, 0, 50, 10], "component": "shared/label" } ] }""");

        _library.ComponentFiles().ShouldBe(["shared/label", "user"]);
        _library.UsersOf("shared/label").ShouldBe(["user"]);
    }

    public sealed class Model
    {
        public string Name => "Tim";
    }
}

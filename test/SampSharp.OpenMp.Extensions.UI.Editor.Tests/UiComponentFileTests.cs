using Microsoft.Extensions.DependencyInjection;
using Moq;
using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;
using Shouldly;
using Xunit;
using DialogResponse = SampSharp.Entities.SAMP.DialogResponse;

namespace SampSharp.Entities.Extensions.UI.Editor.Tests;

public sealed class UiComponentFileTests : IDisposable
{
    private const string Row = """{ "elements": [ { "type": "panel", "rect": [0, 0, 50, 15], "color": "#000000" } ] }""";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly FakeSurface _surface = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly Mock<Player> _player = new(MockBehavior.Loose, null!, default(IPlayer));
    private readonly UiFileViewStore _store;
    private readonly UiViewLibrary _library;
    private readonly UiEditorService _service;

    public UiComponentFileTests()
    {
        _player.Setup(x => x.Entity).Returns(EntityId.NewEntityId());
        _store = new UiFileViewStore(_directory);

        var environment = new SampSharpEnvironment(GetType().Assembly, default, default, null!, Environments.Development);
        var models = new UiModels(new ServiceCollection().BuildServiceProvider(), [new UiModelAssembly(GetType().Assembly)]);
        _library = new UiViewLibrary([_store], environment);
        _service = new UiEditorService(_surface, _dialogs, environment, new UiEditorOptions(), TimeProvider.System,
            _surface.Entities, _library, models);
    }

    private EditorSession Session => _service.Find(_player.Object)!;

    public void Dispose()
    {
        Directory.Delete(_directory, true);
    }

    [Fact]
    public void Make_component_should_save_it_in_a_file_of_its_own()
    {
        WriteView("""{ "type": "panel", "rect": [10, 20, 50, 15], "color": "#000000" }""");
        Open();

        Edit("Make component");
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, "shared/row"));
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 1, null));
        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));

        _store.Read("shared/row").ShouldBeNull();
        Save();

        var view = UiDocument.Parse(_store.Read("main")!);
        view.Components.ShouldBeNull();
        view.Elements.ShouldHaveSingleItem().Component.ShouldBe("shared/row");
        string.Join(' ', UiDocumentComponent.Parse(_store.Read("shared/row")!).Elements[0].Rect!).ShouldBe("0 0 50 15");
    }

    [Fact]
    public void Add_should_leave_empty_what_the_model_lacks()
    {
        _store.Write("shared/row", """
            { "elements": [ { "type": "button", "rect": [0, 0, 50, 15], "caption": "{Unknown}", "click": "Missing", "background": "#000000" } ] }
            """);
        WriteView("");
        Open();

        ClickButton("Add");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 6, null));
        Save();

        var element = UiDocument.Parse(_store.Read("main")!).Elements.ShouldHaveSingleItem();
        element.Parameters!["click"].ShouldBeEmpty();
        element.Parameters["caption"].ShouldBeEmpty();
        var component = UiDocumentComponent.Parse(_store.Read("shared/row")!);
        component.Parameters!["click"].ShouldBe("Missing");
        component.Elements[0].Click.ShouldBe("{$click}");
    }

    [Fact]
    public void Add_should_offer_the_component_files()
    {
        _store.Write("shared/row", Row);
        WriteView("");
        Open();

        ClickButton("Add");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 6, null));
        Save();

        var element = UiDocument.Parse(_store.Read("main")!).Elements.ShouldHaveSingleItem();
        element.Component.ShouldBe("shared/row");
        string.Join(' ', element.Rect!).ShouldBe("270 200 50 15");
        _store.Read("shared/row").ShouldBe(Row);
    }

    [Fact]
    public void Edit_component_should_save_the_change_to_its_file()
    {
        _store.Write("shared/row", Row);
        WriteView("""{ "type": "include", "rect": [10, 20, 50, 15], "component": "shared/row" }""");
        Open();

        Edit("Edit shared component");
        ClickButton("Copy");
        ClickButton("Back");
        Save();

        UiDocumentComponent.Parse(_store.Read("shared/row")!).Elements.Count.ShouldBe(2);
        UiDocument.Parse(_store.Read("main")!).Components.ShouldBeNull();
        _store.Read("main")!.ShouldContain("shared/row");
    }

    [Fact]
    public void Move_component_to_file_should_keep_the_uses_of_the_view()
    {
        _store.Write("main", $$"""
            {
              "model": "{{typeof(UiViewBrowserTests.BrowserModel).FullName}}",
              "elements": [ { "type": "include", "rect": [10, 20, 50, 15], "component": "row" } ],
              "components": { "row": {{Row}} }
            }
            """);
        Open();

        Edit("Move component to file");
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, ""));
        Save();

        var view = UiDocument.Parse(_store.Read("main")!);
        view.Components.ShouldBeNull();
        view.Elements[0].Component.ShouldBe("row");
        _library.UsersOf("row").ShouldBe(["main"]);
    }

    [Theory]
    [InlineData("main")]
    [InlineData("../outside")]
    public void Move_component_to_file_should_refuse_a_name_which_is_taken_or_invalid(string name)
    {
        _store.Write("main", $$"""
            {
              "model": "{{typeof(UiViewBrowserTests.BrowserModel).FullName}}",
              "elements": [ { "type": "include", "rect": [10, 20, 50, 15], "component": "row" } ],
              "components": { "row": {{Row}} }
            }
            """);
        Open();

        Edit("Move component to file");
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, name));

        _dialogs.Dialog.ShouldBeOfType<MessageDialog>();
        _store.GetNames().ShouldBe(["main"]);
    }

    [Fact]
    public void Browse_should_not_delete_a_component_which_a_view_uses()
    {
        _store.Write("row", Row);
        WriteView("""{ "type": "include", "rect": [10, 20, 50, 15], "component": "row" }""");
        _service.Browse(_player.Object);

        // The component follows "main"; "Delete" is its third option.
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 1, null));
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 2, null));

        _dialogs.Dialog.ShouldBeOfType<MessageDialog>();
        _store.GetNames().ShouldBe(["main", "row"]);
    }

    private void WriteView(string element)
    {
        _store.Write("main", $$"""{ "model": "{{typeof(UiViewBrowserTests.BrowserModel).FullName}}", "elements": [ {{element}} ] }""");
    }

    private void Open()
    {
        _service.Open(_player.Object, "main");
    }

    private void Edit(string option)
    {
        ClickButton("Edit");
        var table = _dialogs.Dialog.ShouldBeOfType<TablistDialog>();
        var row = table.ToList().FindIndex(x => x.Columns[0] == option);
        row.ShouldBeGreaterThanOrEqualTo(0, option);
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, row, null));
    }

    private void Save()
    {
        ClickButton("Save");
        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));
    }

    // A button of the toolbar is its background, followed by its caption.
    private void ClickButton(string caption)
    {
        var alive = _surface.Handles.Where(x => !x.Destroyed).ToList();
        var index = alive.FindIndex(1, x => x.Applied[^1].Text == caption && alive[alive.IndexOf(x) - 1].Applied[^1].Selectable);

        Session.Click(alive[index - 1].Id);
    }
}

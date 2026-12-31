using Microsoft.Extensions.DependencyInjection;
using Moq;
using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.SAMP.UI.Editor.Tests;

public sealed class UiViewBrowserTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly FakeSurface _surface = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly Mock<Player> _player = new(MockBehavior.Loose, null!, default(IPlayer));
    private readonly UiFileViewStore _store;
    private readonly UiEditorService _service;

    public UiViewBrowserTests()
    {
        _store = new UiFileViewStore(_directory);
        _store.Write("shops/main", $$"""{ "model": "{{typeof(BrowserModel).FullName}}", "elements": [] }""");

        var environment = new SampSharpEnvironment(GetType().Assembly, default, default, null!, Environments.Development);
        var services = new ServiceCollection().BuildServiceProvider();
        var models = new UiModels(services, [new UiModelAssembly(GetType().Assembly)]);
        _service = new UiEditorService(_surface, _dialogs, environment, new UiEditorOptions(), TimeProvider.System,
            new UiViewLibrary(_store, environment), models);
    }

    public void Dispose()
    {
        Directory.Delete(_directory, true);
    }

    [Fact]
    public void Browse_should_open_a_view_in_a_folder_with_the_sample_of_its_model()
    {
        _service.Browse(_player.Object);

        // The folder, then the view below "..".
        Pick(0);
        Pick(1);

        _service.Find(_player.Object).ShouldNotBeNull();
        _surface.Handles.Any(x => !x.Destroyed && x.Applied[^1].Text?.StartsWith("No elements", StringComparison.Ordinal) == true)
            .ShouldBeTrue();
    }

    [Fact]
    public void Browse_should_create_a_view_of_the_chosen_model()
    {
        _service.Browse(_player.Object);

        // "New view" is below the folder.
        Pick(1);
        var model = new UiModels(new ServiceCollection().BuildServiceProvider(), [new UiModelAssembly(GetType().Assembly)])
            .Types.ToList().IndexOf(typeof(BrowserModel));
        Pick(model);
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, "menus/new"));

        UiDocument.Parse(_store.Read("menus/new")!).Model.ShouldBe(typeof(BrowserModel).FullName);
        _service.Find(_player.Object).ShouldNotBeNull();
    }

    [Fact]
    public void Open_should_show_placeholders_for_a_model_without_a_sample()
    {
        _store.Write("plain", $$"""
            {
              "model": "{{typeof(PlainModel).FullName}}",
              "components": { "row": { "elements": [ { "type": "text", "rect": [0, 0, 50, 10], "text": "{Title}" } ] } },
              "elements": [
                { "type": "text", "rect": [1, 1, 50, 10], "text": "Hi {Name}", "visible": "{Shown}" },
                { "type": "panel", "rect": [1, 20, 50, 10], "color": "{Fill}" },
                { "type": "sprite", "rect": [1, 40, 10, 10], "sprite": "{Icon}" },
                { "type": "repeat", "rect": [1, 60, 50, 10], "component": "row", "source": "{Rows}", "count": 8 }
              ]
            }
            """);

        _service.Open(_player.Object, "plain");

        var shown = _surface.Handles.Where(x => !x.Destroyed).Select(x => x.Applied[^1]).ToList();
        shown.ShouldContain(x => x.Text == "Hi {Name}");
        shown.ShouldContain(x => x.Text == "LD_SPAC:white" && x.Color == Color.White);
        shown.Count(x => x.Text == "{Title}").ShouldBe(3);
    }

    private void Pick(int row)
    {
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, row, null));
    }

    // It has no sample, and a constructor which the services cannot call.
    [UiModel]
    public sealed class PlainModel(string name)
    {
        public string Name => name;

        public bool Shown => false;

        public Color Fill { get; set; }

        public string? Icon { get; set; }

        public IReadOnlyList<RowModel> Rows { get; } = [];
    }

    public sealed class RowModel(string title)
    {
        public string Title => title;
    }

    [UiModel]
    public sealed class BrowserModel
    {
        [UiSample]
        public static BrowserModel Sample()
        {
            return new BrowserModel();
        }
    }
}

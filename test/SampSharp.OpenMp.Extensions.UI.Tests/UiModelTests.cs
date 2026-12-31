using Moq;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.SAMP.UI.Tests;

public sealed partial class UiModelTests
{
    private readonly FakeSurface _surface = new();
    private readonly Player _player = new Mock<Player>(MockBehavior.Loose, null!, default(SampSharp.OpenMp.Core.Api.IPlayer)).Object;

    private static readonly UiView<Bar> _view = UiView.Create<Bar>(ui => ui.Text(new UiRect(0, 0, 10, 10), ui.Bind(x => $"{x.Health} {x.Name}")));

    [Fact]
    public void Flush_should_show_a_change_of_a_generated_property_of_a_component()
    {
        var service = new UiService(_surface);
        var model = new Bar();
        service.Show(_player, _view, model);

        model.Health = 5;
        service.Flush();

        _surface.Handles[0].Applied[^1].Text.ShouldBe("5 a");
        _surface.Handles[0].Applied.Count.ShouldBe(2);
    }

    [Fact]
    public void Flush_should_show_a_change_which_is_notified()
    {
        var service = new UiService(_surface);
        var model = new Bar();
        service.Show(_player, _view, model);

        model.Rename("b");
        service.Flush();

        _surface.Handles[0].Applied[^1].Text.ShouldBe("0 b");
    }

    [Fact]
    public void Flush_should_not_follow_a_model_after_its_view_is_closed()
    {
        var service = new UiService(_surface);
        var model = new Bar();
        service.Show(_player, _view, model).Close();

        model.Health = 5;
        service.Flush();

        _surface.Handles[0].Applied.Count.ShouldBe(1);
    }

    [Fact]
    public void Update_should_show_a_component_of_a_player_until_it_is_destroyed()
    {
        var store = new Mock<IUiViewStore>();
        store.Setup(x => x.GetNames()).Returns(["bar"]);
        store.Setup(x => x.Read("bar")).Returns(
            $$"""{ "model": "{{typeof(Bar).FullName}}", "elements": [ { "type": "text", "rect": [0, 0, 10, 10], "text": "{Health}" } ] }""");

        var component = new Bar();
        var entities = new Mock<IEntityManager>();
        entities.Setup(x => x.GetComponents<Bar>()).Returns([component]);
        entities.Setup(x => x.GetComponent<Player>(It.IsAny<EntityId>())).Returns(_player);

        var library = new UiViewLibrary([store.Object]);
        var models = new UiModels(new EmptyServices(), [new UiModelAssembly(typeof(Bar).Assembly)]);
        var views = new UiComponentViews(new UiService(_surface, library), library, models, entities.Object);

        views.Update();
        views.Update();
        _surface.Handles.ShouldHaveSingleItem().Destroyed.ShouldBeFalse();

        component.Alive = false;
        entities.Setup(x => x.GetComponents<Bar>()).Returns([]);
        views.Update();

        _surface.Handles.ShouldHaveSingleItem().Destroyed.ShouldBeTrue();
    }

    private sealed class EmptyServices : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            return null;
        }
    }

    [UiModel]
    public sealed partial class Bar : Component
    {
        private string _name = "a";

        public bool Alive { get; set; } = true;

        public override bool IsComponentAlive => Alive;

        public partial int Health { get; set; }

        public string Name => _name;

        public void Rename(string name)
        {
            _name = name;
            this.NotifyChanged();
        }
    }
}

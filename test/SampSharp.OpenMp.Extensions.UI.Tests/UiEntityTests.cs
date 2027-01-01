using System.Globalization;
using Moq;
using SampSharp.Entities.SAMP;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Tests;

public class UiEntityTests
{
    private readonly FakeSurface _surface = new();
    private readonly IEntityManager _entities;
    private readonly UiService _service;
    private readonly UiComponentViews _views;
    private readonly Player _player;

    public UiEntityTests()
    {
        var store = new Mock<IUiViewStore>();
        store.Setup(x => x.GetNames()).Returns(["bar"]);
        store.Setup(x => x.Read("bar")).Returns(
            $$"""{ "model": "{{typeof(UiModelTests.Bar).FullName}}", "elements": [ { "type": "text", "rect": [0, 0, 10, 10], "text": "{Health}" } ] }""");

        var library = new UiViewLibrary([store.Object]);
        var models = new UiModels(new EmptyServices(), [new UiModelAssembly(typeof(UiModelTests.Bar).Assembly)]);
        _entities = _surface.Entities;
        _service = new UiService(_surface, _entities, library);
        _views = new UiComponentViews(_service, library, models, _entities);
        _player = TestPlayer.Add(_entities);
    }

    [Fact]
    public void Add_should_show_the_views_of_components_on_and_below_the_player()
    {
        var onPlayer = _entities.AddComponent<UiModelTests.Bar>(_player.Entity);
        var nested = AddBar(EntityId.NewEntityId(), AddEntity(_player.Entity));

        _views.Add(onPlayer);
        _views.Add(nested);
        _views.Add(nested);
        _views.Update();

        _surface.Handles.Count.ShouldBe(2);
        _entities.GetChildren(nested.Entity).ShouldHaveSingleItem();
    }

    [Fact]
    public void Add_should_not_show_a_component_without_a_player()
    {
        _views.Add(AddBar(EntityId.NewEntityId(), default));
        _views.Update();

        _surface.Handles.ShouldBeEmpty();
    }

    [Fact]
    public void Destroying_an_entity_above_a_component_should_close_its_view()
    {
        var group = AddEntity(_player.Entity);
        var bar = AddBar(EntityId.NewEntityId(), group);
        _views.Add(bar);
        _views.Update();

        _entities.Destroy(group);

        _surface.Handles.ShouldHaveSingleItem().Destroyed.ShouldBeTrue();
    }

    [Fact]
    public void Destroying_the_player_should_close_its_views()
    {
        var instance = _service.Show(_player, new UiModelTests.Bar());

        _entities.Destroy(_player.Entity);

        instance.IsClosed.ShouldBeTrue();
        _surface.Handles.ShouldHaveSingleItem().Destroyed.ShouldBeTrue();
        _entities.GetComponents<UiViewComponent>().ShouldBeEmpty();
    }

    [Fact]
    public void Close_should_remove_the_entity_of_the_view()
    {
        _service.Show(_player, new UiModelTests.Bar()).Close();

        _entities.GetChildren(_player.Entity).ShouldBeEmpty();
    }

    [Fact]
    public void CloseAll_should_close_nested_views()
    {
        _views.Add(AddBar(EntityId.NewEntityId(), AddEntity(_player.Entity)));
        _views.Update();

        _service.CloseAll(_player);

        _surface.Handles.ShouldHaveSingleItem().Destroyed.ShouldBeTrue();
    }

    [Fact]
    public void SetCulture_should_keep_the_culture_on_the_player()
    {
        _service.SetCulture(_player, CultureInfo.GetCultureInfo("nl-NL"));
        _entities.GetComponent<UiCultureComponent>(_player.Entity).ShouldNotBeNull();

        _service.SetCulture(_player, null);

        _entities.GetComponent<UiCultureComponent>(_player.Entity).ShouldBeNull();
    }

    private UiModelTests.Bar AddBar(EntityId entity, EntityId parent)
    {
        return _entities.AddComponent<UiModelTests.Bar>(entity, parent);
    }

    private EntityId AddEntity(EntityId parent)
    {
        var entity = EntityId.NewEntityId();
        _entities.AddComponent<Group>(entity, parent);
        return entity;
    }

    private sealed class Group : Component;

    private sealed class EmptyServices : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            return null;
        }
    }
}

using SampSharp.Entities.SAMP;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Tests;

public class UiLifetimeTests
{
    private readonly FakeSurface _surface = new();
    private readonly UiService _service;
    private readonly Player _player;

    public UiLifetimeTests()
    {
        _service = new UiService(_surface, _surface.Entities);
        _player = TestPlayer.Add(_surface.Entities);
    }

    private static UiView<Model> View => UiView.Create<Model>(ui => ui.Text(new UiRect(0, 0, 60, 10), x => x.Title));

    [Fact]
    public void Add_which_fails_should_leave_nothing_which_follows_the_model()
    {
        var model = new Model();
        var board = _service.CreateShared(View, model);
        _surface.SharedCapacity = 0;
        Should.Throw<InvalidOperationException>(() => board.Add(_player));

        _surface.SharedCapacity = 2048;
        model.Title = "new";
        model.NotifyChanged();
        _service.Flush();

        _surface.Shared.ShouldBeEmpty();
        _surface.Entities.GetComponents<UiSharedViewComponent>().ShouldBeEmpty();
    }

    [Fact]
    public void Flush_should_update_the_other_views_when_one_fails()
    {
        _surface.Capacity = 2;
        var failing = new Model { Title = "" };
        var other = new Model { Title = "a" };
        _service.Show(_player, View, failing);
        _service.Show(_player, View, other);
        _service.Show(_player, View, new Model());

        failing.Title = "b";
        failing.NotifyChanged();
        other.Title = "c";
        other.NotifyChanged();
        _service.Flush();

        _surface.Handles.Where(x => !x.Destroyed).Select(x => x.Applied[^1].Text).ShouldBe(["c", "title"]);
    }

    [Fact]
    public void Change_of_a_text_only_should_not_show_a_global_text_draw_again()
    {
        var model = new Model();
        _service.CreateShared(View, model).Add(_player);
        var textDraw = _surface.Shared.Single();
        var shows = textDraw.Shows;

        model.Title = "new";
        model.NotifyChanged();
        _service.Flush();

        textDraw.Text.ShouldBe("new");
        textDraw.Shows.ShouldBe(shows);
    }

    [Fact]
    public void Player_should_not_render_a_shared_view_without_personal_elements()
    {
        var renders = 0;
        var view = UiView.Create<Model>(ui => ui.Text(new UiRect(0, 0, 60, 10), x =>
        {
            renders++;
            return x.Title;
        }));
        var model = new Model();
        var board = _service.CreateShared(view, model);
        board.Add(_player);
        board.Add(TestPlayer.Add(_surface.Entities));

        model.NotifyChanged();
        _service.Flush();

        renders.ShouldBe(2);
    }

    [Fact]
    public void Destroying_the_entity_of_a_shared_view_should_remove_it()
    {
        var board = _service.CreateShared(View, new Model());
        board.Add(_player);
        var entity = _surface.Entities.GetComponents<UiSharedViewComponent>().Single().Entity;
        _surface.Shared.Single().Parent.ShouldBe(entity);

        _surface.Entities.Destroy(entity);

        board.Players.ShouldBeEmpty();
        _surface.Shared.Single().Destroyed.ShouldBeTrue();
    }

    [Fact]
    public void Closed_should_occur_once_when_a_view_is_closed()
    {
        var instance = _service.Show(_player, View, new Model());
        var closed = 0;
        instance.Closed += (_, _) => closed++;

        instance.Close();
        instance.Close();

        closed.ShouldBe(1);
    }

    [Fact]
    public void Closed_of_a_shared_view_should_occur_when_it_is_closed_and_not_when_a_player_is_removed()
    {
        var board = _service.CreateShared(View, new Model());
        var closed = 0;
        board.Closed += (_, _) => closed++;
        board.Add(_player);

        board.Remove(_player);
        closed.ShouldBe(0);

        board.Close();
        board.Close();
        closed.ShouldBe(1);
    }

    private sealed class Model
    {
        public string Title { get; set; } = "title";
    }
}

using SampSharp.Entities.SAMP;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Tests;

public class UiSharedViewTests
{
    private readonly FakeSurface _surface = new();
    private readonly UiService _service;
    private readonly Player _first;
    private readonly Player _second;
    private readonly Model _model = new();

    public UiSharedViewTests()
    {
        _service = new UiService(_surface, _surface.Entities);
        _first = TestPlayer.Add(_surface.Entities);
        _second = TestPlayer.Add(_surface.Entities);
    }

    private IEnumerable<FakeSharedTextDraw> Shared => _surface.Shared.Where(x => !x.Destroyed).OrderBy(x => x.Order);

    private IEnumerable<string> Own => _surface.Handles.Where(x => !x.Destroyed).Select(x => x.Applied[^1].Text);

    [Fact]
    public void Elements_should_be_global_text_draws_for_all_players()
    {
        var board = Board();
        board.Add(_first);
        board.Add(_second);

        _model.Title = "new";
        _service.Flush();

        Own.ShouldBeEmpty();
        Shared.Select(x => x.Text).ShouldBe(["new"]);
        Shared.Single().Viewers.Count.ShouldBe(2);
    }

    [Fact]
    public void Element_of_a_component_should_be_a_text_draw_of_each_player_with_it()
    {
        var score = _surface.Entities.AddComponent<SharedViewScore>(_second.Entity);
        var board = Board("""{ "type": "text", "rect": [0, 20, 60, 10], "text": "{SharedViewScore.Points}" }""");
        board.Add(_first);
        board.Add(_second);

        Own.ShouldBe(["0"]);

        score.Points = 2;
        score.NotifyChanged();
        _service.Flush();

        Own.ShouldBe(["2"]);
        Shared.Count().ShouldBe(1);
    }

    [Fact]
    public void Element_marked_personal_should_be_a_text_draw_of_each_player()
    {
        var board = Board("""{ "type": "text", "rect": [0, 20, 60, 10], "text": "mine", "personal": true }""");

        board.Add(_first);
        board.Add(_second);

        Own.ShouldBe(["mine", "mine"]);
        Shared.Select(x => x.Text).ShouldBe(["title"]);
    }

    [Fact]
    public void Element_on_top_of_a_personal_one_should_be_personal_too()
    {
        var board = Board("""
            { "type": "text", "rect": [0, 20, 60, 10], "text": "{SharedViewScore.Points}" },
            { "type": "text", "rect": [0, 20, 60, 10], "text": "label" }
            """);

        board.Add(_first);

        Shared.Select(x => x.Text).ShouldBe(["title"]);
        Own.ShouldBe(["label"]);
    }

    [Fact]
    public void Click_on_a_global_text_draw_should_pass_the_player_who_clicked()
    {
        var board = Board("""{ "type": "panel", "rect": [0, 20, 10, 10], "color": "#000000", "click": "Press" }""");
        board.Add(_first);
        board.Add(_second);

        _service.ClickShared(_second, Shared.Last().Id);

        _model.Clicked.ShouldHaveSingleItem().ShouldBeSameAs(_second);
    }

    [Fact]
    public void Removing_the_last_player_should_free_the_text_draws()
    {
        var board = Board();
        board.Add(_first);
        board.Add(_second);

        board.Remove(_first);

        board.Players.ShouldHaveSingleItem().ShouldBeSameAs(_second);
        Shared.Single().Viewers.ShouldHaveSingleItem().ShouldBeSameAs(_second);

        board.Close();

        Shared.ShouldBeEmpty();
        board.IsClosed.ShouldBeTrue();
    }

    [Fact]
    public void Add_should_say_that_the_server_has_no_global_text_draws_left()
    {
        _surface.SharedCapacity = 0;
        var board = Board();

        Should.Throw<InvalidOperationException>(() => board.Add(_first)).Message.ShouldContain("no global text draws left");
    }

    private UiSharedInstance<Model> Board(string? extra = null)
    {
        var more = extra == null ? "" : $", {extra}";

        return _service.CreateShared(UiView.Parse<Model>($$"""
            { "elements": [ { "type": "text", "rect": [0, 0, 60, 10], "text": "{Title}" }{{more}} ] }
            """), _model);
    }

    private sealed class Model
    {
        private string _title = "title";

        public string Title
        {
            get => _title;
            set => this.SetProperty(ref _title, value);
        }

        public List<Player> Clicked { get; } = [];

        public Action<Player> Press => Clicked.Add;
    }
}

public sealed class SharedViewScore : Component
{
    public int Points { get; set; }
}

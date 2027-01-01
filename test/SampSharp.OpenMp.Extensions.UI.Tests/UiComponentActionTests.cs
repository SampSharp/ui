using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Tests;

public class UiComponentActionTests
{
    private readonly FakeSurface _surface = new();
    private readonly UiService _service;

    public UiComponentActionTests()
    {
        _service = new UiService(_surface, _surface.Entities);
    }

    [Fact]
    public void Click_should_pass_the_component_of_the_player_who_clicked()
    {
        var first = TestPlayer.Add(_surface.Entities);
        var second = TestPlayer.Add(_surface.Entities);
        var score = _surface.Entities.AddComponent<Score>(second.Entity);
        var board = _service.CreateShared(View, new Model());
        board.Add(first);
        board.Add(second);

        _service.ClickShared(second, _surface.Shared[^1].Id);

        score.Points.ShouldBe(1);
    }

    [Fact]
    public void Click_should_be_ignored_when_the_player_has_no_such_component()
    {
        var model = new Model();
        _service.Show(TestPlayer.Add(_surface.Entities), View, model);

        Should.NotThrow(() => _service.Click(_surface.Handles[0].Id));
    }

    private static UiView<Model> View => UiView.Parse<Model>("""
        { "elements": [ { "type": "panel", "rect": [0, 0, 10, 10], "color": "#000000", "click": "Add" } ] }
        """);

    private sealed class Score : Component
    {
        public int Points { get; set; }
    }

    private sealed class Model
    {
        public Action<Score> Add { get; } = score => score.Points++;
    }
}

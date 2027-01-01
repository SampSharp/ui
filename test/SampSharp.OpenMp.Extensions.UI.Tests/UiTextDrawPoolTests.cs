using SampSharp.Entities.SAMP;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Tests;

public class UiTextDrawPoolTests
{
    private readonly FakeSurface _surface = new();
    private readonly UiService _service;
    private readonly Player _player = TestPlayer.Create();
    private readonly Model _model = new();

    public UiTextDrawPoolTests()
    {
        _service = new UiService(_surface, _surface.Entities);
    }

    private IEnumerable<string> Shown => _surface.Handles.Where(x => !x.Destroyed).OrderBy(x => x.Order).Select(x => x.Applied[^1].Text);

    [Fact]
    public void Hidden_element_should_not_take_a_text_draw()
    {
        var instance = Show();

        Shown.ShouldBe(["a", "c"]);

        _model.Middle = true;
        instance.Refresh();

        Shown.ShouldBe(["a", "b", "c"]);

        _model.Middle = false;
        instance.Refresh();

        Shown.ShouldBe(["a", "c"]);
    }

    [Fact]
    public void Appearing_element_should_only_move_the_ones_above_it()
    {
        var instance = Show();
        var first = _surface.Handles[0];

        _model.Middle = true;
        instance.Refresh();

        first.Destroyed.ShouldBeFalse();
        first.Applied.Count.ShouldBe(1);
    }

    [Fact]
    public void Refresh_should_place_the_view_again_when_there_is_no_room_above()
    {
        _surface.Capacity = 4;
        var other = _service.Show(_player, Panels(), _model);
        var instance = Show();
        other.Close();

        _model.Middle = true;
        instance.Refresh();

        Shown.ShouldBe(["a", "b", "c"]);
    }

    [Fact]
    public void Show_should_fail_when_the_player_has_no_text_draws_left()
    {
        _surface.Capacity = 1;

        Should.Throw<InvalidOperationException>(() => Show()).Message.ShouldContain("no text draws left");

        _surface.Handles.ShouldAllBe(x => x.Destroyed);
    }

    private UiInstance<Model> Show()
    {
        return _service.Show(_player, UiView.Parse<Model>("""
            {
              "elements": [
                { "type": "text", "rect": [0, 0, 60, 10], "text": "a" },
                { "type": "text", "rect": [0, 10, 60, 10], "text": "b", "visible": "{Middle}" },
                { "type": "text", "rect": [0, 20, 60, 10], "text": "c" }
              ]
            }
            """), _model);
    }

    private static UiView<Model> Panels()
    {
        return UiView.Parse<Model>("""
            {
              "elements": [
                { "type": "text", "rect": [0, 0, 60, 10], "text": "x" },
                { "type": "text", "rect": [0, 10, 60, 10], "text": "y" }
              ]
            }
            """);
    }

    private sealed class Model
    {
        public bool Middle { get; set; }
    }
}

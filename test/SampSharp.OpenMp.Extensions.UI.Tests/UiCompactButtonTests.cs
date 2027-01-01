using SampSharp.Entities.SAMP;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Tests;

public class UiCompactButtonTests
{
    private readonly FakeSurface _surface = new();
    private readonly UiService _service;

    public UiCompactButtonTests()
    {
        _service = new UiService(_surface, _surface.Entities);
    }

    [Fact]
    public void Compact_button_should_use_a_clickable_box_and_a_flush()
    {
        var model = new Model();
        Show("""
            { "type": "button", "rect": [0, 0, 60, 16], "caption": "a", "click": "Press", "background": "#000000", "compact": true }
            """, model);

        _surface.Handles.Count.ShouldBe(2);
        var button = _surface.Handles[0].Applied.ShouldHaveSingleItem();
        button.BoxColor.ShouldNotBeNull();
        button.Selectable.ShouldBeTrue();
        _surface.Handles[1].Applied.ShouldHaveSingleItem().Font.ShouldBe(TextDrawFont.Slim);

        _service.Click(_surface.Handles[0].Id);
        model.Clicks.ShouldBe(1);
    }

    [Fact]
    public void Boxes_which_follow_each_other_should_share_a_flush()
    {
        var model = new Model();
        Show("""
            { "type": "button", "rect": [0, 0, 60, 16], "caption": "a", "click": "Press", "background": "#000000", "compact": true },
            { "type": "button", "rect": [0, 20, 60, 16], "caption": "b", "click": "Press", "background": "#000000", "compact": true },
            { "type": "panel", "rect": [0, 40, 10, 10], "color": "#00000080" },
            { "type": "button", "rect": [0, 60, 60, 16], "caption": "c", "click": "Press", "background": "#000000" }
            """, model);

        // Two compact buttons, their flush, the panel and the two of the other button.
        _surface.Handles.Count.ShouldBe(6);
        _surface.Handles[2].Applied[0].Text.ShouldBe("_");
        _surface.Handles[3].Applied[0].Font.ShouldBe(TextDrawFont.DrawSprite);

        _service.Click(_surface.Handles[4].Id);
        model.Clicks.ShouldBe(1);
    }

    [Fact]
    public void Refresh_should_move_text_draws_up_when_a_box_appears_below_them()
    {
        var model = new Model();
        var instance = Show("""
            { "type": "text", "rect": [0, 0, 60, 10], "text": "a", "box": "#000000", "visible": "{Boxed}" },
            { "type": "panel", "rect": [0, 20, 10, 10], "color": "#00000080" }
            """, model);
        _surface.Handles.Count.ShouldBe(1);

        model.Boxed = true;
        instance.Refresh();

        _surface.Handles.Count(x => !x.Destroyed).ShouldBe(3);
        var live = _surface.Handles.Where(x => !x.Destroyed).OrderBy(x => x.Order).ToList();
        live[0].Applied[^1].BoxColor.ShouldNotBeNull();
        live[1].Applied[^1].Text.ShouldBe("_");
        live[2].Applied[^1].Font.ShouldBe(TextDrawFont.DrawSprite);
    }

    private UiInstance<Model> Show(string elements, Model model)
    {
        return _service.Show(TestPlayer.Create(), UiView.Parse<Model>($$"""{ "elements": [ {{elements}} ] }"""), model);
    }

    private sealed class Model
    {
        public int Clicks { get; private set; }

        public bool Boxed { get; set; }

        public Action Press => () => Clicks++;
    }
}

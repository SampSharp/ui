using Moq;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.SAMP.UI.Tests;

public class UiDocumentTests
{
    [Fact]
    public void Parse_should_bind_to_model()
    {
        var view = UiView.Parse<Model>("""
            {
              "elements": [
                { "type": "text", "rect": [0, 0, 100, 12], "text": "{{hp}} {Health:0}/{Name}", "color": "#FF000080" },
                { "type": "progressBar", "rect": [0, 20, 100, 10], "value": "{Health}", "max": 200, "fill": "{Fill}", "background": "#000000" }
              ]
            }
            """);

        var result = view.Render(new Model());

        result[0].Text.ShouldBe("{hp} 50/Bob");
        result[0].Color.ShouldBe(new Color(255, 0, 0, 128));
        result[3].TextSize.X.ShouldBe(24.4f, 0.001f);
        result[3].Color.ShouldBe(Color.Blue);
    }

    [Fact]
    public void Parse_should_read_the_style_of_a_progress_bar()
    {
        var view = UiView.Parse<Model>("""
            { "elements": [ { "type": "progressBar", "rect": [0, 0, 10, 100], "value": "{Health}", "fill": "#FF0000",
              "direction": "Up", "border": [1, 2], "borderColor": "#FFFFFF" } ] }
            """);

        var result = view.Render(new Model());

        result[0].Color.ShouldBe(Color.White);
        result[2].Position.ShouldBe(new System.Numerics.Vector2(1, 50));
        result[2].TextSize.ShouldBe(new System.Numerics.Vector2(8, 48));
    }

    [Theory]
    [InlineData("\"25\"")]
    [InlineData("25")]
    public void Parse_should_accept_a_fixed_value_for_a_progress_bar(string value)
    {
        var view = UiView.Parse<Model>($$"""
            { "elements": [ { "type": "progressBar", "rect": [0, 0, 100, 10], "value": {{value}}, "fill": "#FF0000", "border": [0, 0] } ] }
            """);

        view.Render(new Model())[2].TextSize.X.ShouldBe(25);
    }

    [Theory]
    [InlineData("""{ "type": "progressBar", "rect": [0, 0, 1, 1], "value": "half", "fill": "#000000" }""")]
    [InlineData("""{ "type": "text", "rect": [0, 0, 1, 1], "text": "{Missing}" }""")]
    [InlineData("""{ "type": "text", "rect": [0, 0, 1, 1], "text": "{Health" }""")]
    [InlineData("""{ "type": "text", "rect": [0, 0, 1], "text": "a" }""")]
    [InlineData("""{ "type": "text", "rect": [0, 0, 1, 1], "txt": "a" }""")]
    [InlineData("""{ "type": "panel", "rect": [0, 0, 1, 1], "color": "red" }""")]
    [InlineData("""{ "type": "progressBar", "rect": [0, 0, 1, 1], "value": "{Name}", "fill": "#000000", "background": "#000000" }""")]
    [InlineData("""{ "type": "button", "rect": [0, 0, 1, 1], "caption": "a", "click": "Missing", "background": "#000000" }""")]
    [InlineData("""{ "type": "progressBar", "rect": [0, 0, 1, 1], "value": "{Health}", "fill": "#000000", "border": [1] }""")]
    [InlineData("""{ "type": "progressBar", "rect": [0, 0, 1, 1], "value": "{Health}", "fill": "#000000", "direction": "Sideways" }""")]
    [InlineData("""{ "type": "circle", "rect": [0, 0, 1, 1] }""")]
    public void Parse_should_throw_for_invalid_element(string element)
    {
        Should.Throw<UiDocumentException>(() => UiView.Parse<Model>($$"""{ "elements": [ {{element}} ] }"""));
    }

    [Fact]
    public void Parse_should_use_defaults_for_omitted_values()
    {
        var view = UiView.Parse<Model>("""{ "elements": [ { "type": "text", "rect": [0, 0, 100, 12], "text": "a" } ] }""");

        view.Render(new Model())[0].Color.ShouldBe(Color.White);
    }

    [Fact]
    public void Parse_should_bind_click_to_method_of_model()
    {
        var view = UiView.Parse<Model>("""
            { "elements": [ { "type": "button", "rect": [0, 0, 10, 10], "caption": "a", "click": "Press", "background": "#000000" } ] }
            """);
        var model = new Model();
        var player = new Mock<Player>(MockBehavior.Loose, null!, default(SampSharp.OpenMp.Core.Api.IPlayer)).Object;
        var surface = new FakeSurface();
        var service = new UiService(surface);

        service.Show(player, view, model);
        service.Click(surface.Handles[0].Id);

        model.Presses.ShouldBe(1);
    }

    public sealed class Model
    {
        public float Health { get; } = 50;
        public string Name { get; } = "Bob";
        public Color Fill { get; } = Color.Blue;
        public int Presses { get; private set; }

        public Action Press => () => Presses++;
    }
}

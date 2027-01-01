using System.Numerics;
using SampSharp.Entities.SAMP;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Tests;

public class UiViewTests
{
    [Theory]
    [InlineData(TextDrawAlignment.Left, 100f, 150f, 10f)]
    [InlineData(TextDrawAlignment.Center, 125f, 10f, 50f)]
    [InlineData(TextDrawAlignment.Right, 150f, 100f, 10f)]
    public void Text_should_translate_rectangle_for_alignment(TextDrawAlignment alignment, float x, float textSizeX, float textSizeY)
    {
        var view = UiView.Create<object>(ui => ui.Text(new UiRect(100, 20, 50, 10), "hi", new UiTextStyle { Alignment = alignment }));

        var result = view.Render(new object())[0];

        result.Position.X.ShouldBe(x);
        result.TextSize.X.ShouldBe(textSizeX);
        result.TextSize.Y.ShouldBe(textSizeY);
    }

    [Theory]
    [InlineData(0.5f, 50f, true)]
    [InlineData(2f, 100f, true)]
    [InlineData(-1f, 0f, false)]
    [InlineData(float.NaN, 0f, false)]
    public void ProgressBar_should_clamp_fill(float fraction, float width, bool visible)
    {
        var view = UiView.Create<object>(ui => ui.ProgressBar(new UiRect(0, 0, 100, 10), _ => fraction, Color.Red, Color.Black,
            style: new UiProgressBarStyle { Border = Vector2.Zero }));

        var fill = view.Render(new object())[2];

        fill.TextSize.X.ShouldBe(width);
        fill.Visible.ShouldBe(visible);
    }

    [Fact]
    public void ProgressBar_should_have_a_border_and_a_darker_background_by_default()
    {
        var view = UiView.Create<object>(ui => ui.ProgressBar(new UiRect(10, 20, 100, 10), _ => 0.5f, Color.Red));

        var result = view.Render(new object());

        result[0].Color.ShouldBe(new Color(0, 0, 0, 255));
        result[0].TextSize.ShouldBe(new Vector2(100, 10));
        result[1].Color.ShouldBe(new Color(127, 0, 0, 255));
        result[1].Position.ShouldBe(new Vector2(12, 22));
        result[2].TextSize.X.ShouldBe(48);
    }

    [Theory]
    [InlineData(UiProgressDirection.Right, 0, 0, 25, 8)]
    [InlineData(UiProgressDirection.Left, 75, 0, 25, 8)]
    [InlineData(UiProgressDirection.Down, 0, 0, 100, 2)]
    [InlineData(UiProgressDirection.Up, 0, 6, 100, 2)]
    public void ProgressBar_should_fill_towards_its_direction(UiProgressDirection direction, float x, float y, float width, float height)
    {
        var view = UiView.Create<object>(ui => ui.ProgressBar(new UiRect(0, 0, 100, 8), _ => 0.25f, Color.Red,
            style: new UiProgressBarStyle { Direction = direction, Border = Vector2.Zero }));

        var result = view.Render(new object());

        result[0].Visible.ShouldBeFalse();
        result[2].Position.ShouldBe(new Vector2(x, y));
        result[2].TextSize.ShouldBe(new Vector2(width, height));
    }

    [Fact]
    public void Text_should_be_hidden_when_empty()
    {
        var view = UiView.Create<object>(ui => ui.Text(new UiRect(0, 0, 100, 10), ""));

        view.Render(new object())[0].Visible.ShouldBeFalse();
    }
}

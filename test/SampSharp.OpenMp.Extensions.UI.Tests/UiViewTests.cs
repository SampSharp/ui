using Shouldly;
using Xunit;

namespace SampSharp.Entities.SAMP.UI.Tests;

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
        var view = UiView.Create<object>(ui => ui.ProgressBar(new UiRect(0, 0, 100, 10), _ => fraction, Color.Red, Color.Black));

        var fill = view.Render(new object())[1];

        fill.TextSize.X.ShouldBe(width);
        fill.Visible.ShouldBe(visible);
    }

    [Fact]
    public void Text_should_be_hidden_when_empty()
    {
        var view = UiView.Create<object>(ui => ui.Text(new UiRect(0, 0, 100, 10), ""));

        view.Render(new object())[0].Visible.ShouldBeFalse();
    }
}

using SampSharp.Entities.SAMP;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Editor.Tests;

public class EditorScreenTests
{
    private readonly FakeSurface _surface = new();

    [Fact]
    public void Show_should_leave_out_the_end_of_a_preview_which_does_not_fit()
    {
        _surface.Capacity = 3;
        var screen = new EditorScreen(_surface, null!, default);
        var style = new UiTextStyle();
        var preview = Enumerable.Range(0, 5)
            .Select(i => UiPrimitive.Label(new UiRect(0, i * 20, 60, 10), $"{i}", style, Color.White, true))
            .ToArray();

        screen.Show(preview, default);
        screen.Show(preview, default);

        _surface.Handles.Where(x => !x.Destroyed).Select(x => x.Applied[^1].Text).ShouldBe(["0", "1", "2"]);
    }
}

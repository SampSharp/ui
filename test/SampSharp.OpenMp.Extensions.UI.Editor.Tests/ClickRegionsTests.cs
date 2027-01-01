using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Editor.Tests;

public class ClickRegionsTests
{
    [Fact]
    public void Create_should_give_each_point_to_the_smallest_element()
    {
        UiRect[] elements = [new(0, 0, 100, 100), new(10, 10, 20, 20), new(20, 20, 30, 30)];

        var regions = ClickRegions.Create(elements).ToList();

        ElementAt(regions, 5, 5).ShouldBe(0);
        ElementAt(regions, 15, 15).ShouldBe(1);
        ElementAt(regions, 25, 25).ShouldBe(1);
        ElementAt(regions, 40, 40).ShouldBe(2);
        regions.Sum(x => x.Rect.Width * x.Rect.Height).ShouldBe(10000);
    }

    [Fact]
    public void Create_should_prefer_the_last_of_equal_elements()
    {
        var regions = ClickRegions.Create([new(0, 0, 10, 10), new(0, 0, 10, 10)]).ToList();

        regions.ShouldHaveSingleItem().Index.ShouldBe(1);
    }

    // Exactly one region may contain a point.
    private static int ElementAt(List<(UiRect Rect, int Index)> regions, float x, float y)
    {
        return regions.Single(r => x >= r.Rect.X && x < r.Rect.X + r.Rect.Width && y >= r.Rect.Y && y < r.Rect.Y + r.Rect.Height).Index;
    }
}

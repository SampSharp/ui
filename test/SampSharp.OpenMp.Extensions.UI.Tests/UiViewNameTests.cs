using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Tests;

public class UiViewNameTests
{
    [Theory]
    [InlineData("", "main", "main")]
    [InlineData("shops", "main", "shops/main")]
    [InlineData("shops", "weapons/main", "shops/weapons/main")]
    [InlineData("shops", "/menus/main", "menus/main")]
    [InlineData("shops/weapons", "../main", "shops/main")]
    [InlineData("shops", "./main", "shops/main")]
    public void Resolve_should_follow_a_path_from_the_folder(string folder, string path, string expected)
    {
        UiViewName.Resolve(folder, path).ShouldBe(expected);
    }

    [Theory]
    [InlineData("", "../main")]
    [InlineData("shops", "../../main")]
    [InlineData("shops", "..")]
    [InlineData("", "shops/")]
    [InlineData("", "a//b")]
    [InlineData("", "a.b")]
    [InlineData("", "")]
    public void Resolve_should_refuse_what_is_not_the_path_of_a_view(string folder, string path)
    {
        UiViewName.Resolve(folder, path).ShouldBeNull();
    }
}

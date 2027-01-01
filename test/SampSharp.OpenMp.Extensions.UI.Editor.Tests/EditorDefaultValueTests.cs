using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Editor.Tests;

public class EditorDefaultValueTests
{
    [Theory]
    [InlineData("button", "align", "Center")]
    [InlineData("text", "align", "Left")]
    [InlineData("button", "shadow", "0")]
    [InlineData("button", "click", null)]
    public void Property_should_have_the_default_of_its_element(string type, string property, string? expected)
    {
        EditorSession.DefaultOf(type, property).ShouldBe(expected);
    }
}

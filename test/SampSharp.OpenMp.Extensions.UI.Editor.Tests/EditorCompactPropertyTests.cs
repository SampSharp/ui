using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Editor.Tests;

public class EditorCompactPropertyTests
{
    [Fact]
    public void Button_should_offer_the_compact_property()
    {
        var properties = EditorDocument.Properties(new UiDocumentElement { Type = "button", Compact = true });

        properties.ShouldContain(("compact", "true"));
    }
}

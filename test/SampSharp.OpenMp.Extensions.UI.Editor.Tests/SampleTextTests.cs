using SampSharp.Entities.SAMP;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Editor.Tests;

public class SampleTextTests
{
    [Fact]
    public void Lines_should_show_the_values_of_a_model_without_its_actions()
    {
        SampleText.Lines(new Model()).ShouldBe([
            "{",
            "  \"Name\": \"Bob\",",
            "  \"Health\": 1.5,",
            "  \"Fill\": \"#FF0000\",",
            "  \"Items\": [{\"Price\":1},{\"Price\":2},{\"Price\":3},\"... 1 more\"]",
            "}"
        ]);
    }

    [Fact]
    public void Lines_should_leave_out_what_a_component_has_of_its_own()
    {
        SampleText.Lines(new Status()).ShouldBe(["{", "  \"Health\": 2", "}"]);
    }

    private sealed class Model
    {
        public string Name => "Bob";

        public float Health => 1.5f;

        public Color Fill => new(255, 0, 0);

        public Action Press => () => { };

        public IReadOnlyList<Item> Items { get; } = [new(1), new(2), new(3), new(4)];
    }

    private sealed record Item(int Price);

    private sealed class Status : Component
    {
        public int Health => 2;
    }
}

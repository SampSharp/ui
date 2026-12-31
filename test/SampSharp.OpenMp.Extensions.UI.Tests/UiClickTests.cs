using Moq;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.SAMP.UI.Tests;

public class UiClickTests
{
    private const string Json = """
        { "elements": [ { "type": "button", "rect": [0, 0, 10, 10], "caption": "a", "click": "Press", "background": "#000000" } ] }
        """;

    private readonly FakeSurface _surface = new();
    private readonly Player _player = new Mock<Player>(MockBehavior.Loose, null!, default(SampSharp.OpenMp.Core.Api.IPlayer)).Object;

    [Fact]
    public void Click_should_pass_the_player_and_the_instance_to_the_action()
    {
        var model = new Model();
        var service = new UiService(_surface);
        var instance = service.Show(_player, UiView.Parse<Model>(Json.Replace("Press", "WithPlayer")), model);
        service.Click(_surface.Handles[0].Id);

        var other = service.Show(_player, UiView.Parse<Model>(Json.Replace("Press", "WithInstance")), model);
        service.Click(_surface.Handles[2].Id);

        model.Player.ShouldBe(_player);
        model.Instance.ShouldBe(other);
        instance.ShouldNotBe(other);
    }

    [Fact]
    public void Parse_should_not_make_an_element_clickable_without_an_action()
    {
        new UiService(_surface).Show(_player, UiView.Parse<Model>(Json), new Model());

        _surface.Handles[0].Applied[0].Selectable.ShouldBeFalse();
    }

    [Fact]
    public void Parse_should_refuse_a_click_which_is_not_an_action_property()
    {
        Should.Throw<UiDocumentException>(() => UiView.Parse<Model>(Json.Replace("Press", "Method")));
    }

    private sealed class Model
    {
        public Player? Player { get; private set; }

        public UiInstance? Instance { get; private set; }

        public Action? Press { get; }

        public Action<Player> WithPlayer => x => Player = x;

        public Action<UiInstance> WithInstance => x => Instance = x;

        public void Method()
        {
        }
    }
}

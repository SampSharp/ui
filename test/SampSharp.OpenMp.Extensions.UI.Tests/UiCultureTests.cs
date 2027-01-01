using System.Globalization;
using Moq;
using SampSharp.Entities.SAMP;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.Extensions.UI.Tests;

public class UiCultureTests
{
    private readonly FakeSurface _surface = new();
    private readonly Player _player = TestPlayer.Create();

    [Fact]
    public void Show_should_format_with_the_culture_of_the_player_or_else_the_global_one()
    {
        var service = new UiService(_surface, _surface.Entities);
        var view = UiView.Parse<Model>("""{ "elements": [ { "type": "text", "rect": [0, 0, 10, 10], "text": "{Value:0.0}" } ] }""");
        service.Show(_player, view, new Model());

        service.SetCulture(_player, CultureInfo.GetCultureInfo("nl-NL"));
        service.Flush();
        _surface.Handles[0].Applied[^1].Text.ShouldBe("1,5");

        service.SetCulture(_player, null);
        service.Flush();
        _surface.Handles[0].Applied[^1].Text.ShouldBe("1.5");

        service.Culture = CultureInfo.GetCultureInfo("de-DE");
        service.Flush();
        _surface.Handles[0].Applied[^1].Text.ShouldBe("1,5");
    }

    [Fact]
    public void Show_should_format_code_views_with_the_invariant_culture_by_default()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("nl-NL");

        try
        {
            var view = UiView.Create<Model>(ui => ui.Text(new UiRect(0, 0, 10, 10), ui.Bind(x => $"{x.Value}")));
            new UiService(_surface, _surface.Entities).Show(_player, view, new Model());

            _surface.Handles[0].Applied[0].Text.ShouldBe("1.5");
            CultureInfo.CurrentCulture.Name.ShouldBe("nl-NL");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private sealed class Model
    {
        public float Value => 1.5f;
    }
}

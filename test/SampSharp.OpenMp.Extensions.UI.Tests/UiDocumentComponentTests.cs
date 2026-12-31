using System.Numerics;
using Moq;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.SAMP.UI.Tests;

public class UiDocumentComponentTests
{
    private const string Json = """
        {
          "elements": [
            { "type": "repeat", "rect": [100, 20, 50, 10], "component": "row", "source": "{Rows}", "count": 3, "columns": 2 },
            { "type": "include", "rect": [5, 6, 50, 10], "component": "row", "source": "{First}" }
          ],
          "components": {
            "row": { "elements": [ { "type": "button", "rect": [1, 2, 40, 8], "caption": "{Name}", "click": "Pick", "background": "#000000" } ] }
          }
        }
        """;

    private readonly FakeSurface _surface = new();
    private readonly Player _player = new Mock<Player>(MockBehavior.Loose, null!, default(SampSharp.OpenMp.Core.Api.IPlayer)).Object;

    [Fact]
    public void Parse_should_place_components_and_pass_their_clicks()
    {
        var model = new Model();
        var service = new UiService(_surface);
        service.Show(_player, UiView.Parse<Model>(Json), model);

        service.Click(_surface.Handles[2].Id);

        model.Rows.Select(x => x.Picked).ShouldBe([0, 1]);
        _surface.Handles.Count.ShouldBe(8);
        _surface.Handles[2].Applied[0].Position.ShouldBe(new Vector2(151, 22));
        _surface.Handles[4].Applied[0].Visible.ShouldBeFalse();
        _surface.Handles[6].Applied[0].Position.ShouldBe(new Vector2(6, 8));
    }

    [Fact]
    public void Parse_should_fill_in_the_parameters_of_each_use()
    {
        var service = new UiService(_surface);
        service.Show(_player, UiView.Parse<Model>("""
            {
              "elements": [
                { "type": "include", "rect": [0, 0, 50, 10], "component": "label" },
                { "type": "include", "rect": [0, 20, 50, 10], "component": "label", "parameters": { "text": "{Name}", "color": "#FF0000" }, "source": "{First}" }
              ],
              "components": {
                "label": {
                  "parameters": { "text": "Default", "color": "#00FF00" },
                  "elements": [ { "type": "text", "rect": [0, 0, 50, 10], "text": "> {$text}", "color": "{$color}" } ]
                }
              }
            }
            """), new Model());

        _surface.Handles.Select(x => x.Applied[^1].Text).ShouldBe(["> Default", "> a"]);
    }

    [Theory]
    [InlineData("\"component\": \"row\", \"source\": \"{First}\"",
        "\"component\": \"row\", \"source\": \"{First}\", \"parameters\": { \"size\": \"1\" }", "no parameter")]
    [InlineData("\"caption\": \"{Name}\"", "\"caption\": \"{$title}\"", "no parameter")]
    [InlineData("\"source\": \"{Rows}\"", "\"source\": \"{Title}\"", "not a list")]
    [InlineData("\"component\": \"row\", \"source\": \"{First}\"", "\"component\": \"column\"", "no component")]
    [InlineData("\"caption\": \"{Name}\"", "\"caption\": \"{Title}\"", "no public property")]
    [InlineData("\"type\": \"button\", \"rect\": [1, 2, 40, 8], \"caption\": \"{Name}\", \"click\": \"Pick\", \"background\": \"#000000\"",
        "\"type\": \"include\", \"rect\": [1, 2, 40, 8], \"component\": \"row\"", "contains itself")]
    public void Parse_should_refuse_an_invalid_component(string search, string replacement, string message)
    {
        var json = Json.Replace(search, replacement);

        Should.Throw<UiDocumentException>(() => UiView.Parse<Model>(json)).Message.ShouldContain(message);
    }

    private sealed class Model
    {
        public string Title => "title";

        public IReadOnlyList<Row> Rows { get; } = [new Row("a"), new Row("b")];

        public Row First => Rows[0];
    }

    private sealed class Row(string name)
    {
        public string Name => name;

        public int Picked { get; private set; }

        public void Pick()
        {
            Picked++;
        }
    }
}

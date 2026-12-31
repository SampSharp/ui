using System.Numerics;
using Moq;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.SAMP.UI.Tests;

public class UiCompositionTests
{
    private readonly FakeSurface _surface = new();
    private readonly UiService _service;
    private readonly Player _player = new Mock<Player>(MockBehavior.Loose, null!, default(SampSharp.OpenMp.Core.Api.IPlayer)).Object;

    private static readonly UiView<Item> _item = UiView.Create<Item>(ui => ui
        .Button(new UiRect(0, 0, 50, 10), ui.Bind(x => x.Name), x => x.Model.Clicks++, Color.Blue));

    private static readonly UiView<List> _list = UiView.Create<List>(ui => ui
        .Repeat(3, _item, x => x.Items, i => new Vector2(100, 20 + i * 15)));

    public UiCompositionTests()
    {
        _service = new UiService(_surface);
    }

    [Fact]
    public void Repeat_should_place_an_item_in_each_slot_and_hide_the_others()
    {
        _service.Show(_player, _list, new List(new Item("a"), new Item("b")));

        _surface.Handles.Count.ShouldBe(6);
        _surface.Handles[2].Applied[0].Position.ShouldBe(new Vector2(100, 35));
        _surface.Handles[4].Applied[0].Visible.ShouldBeFalse();
    }

    [Fact]
    public void Click_in_a_component_should_receive_its_model()
    {
        var list = new List(new Item("a"), new Item("b"));
        _service.Show(_player, _list, list);

        _service.Click(_surface.Handles[2].Id);

        list.Items.Select(x => x.Clicks).ShouldBe([0, 1]);
    }

    [Fact]
    public void Flush_should_show_changes_of_the_model_of_a_component()
    {
        var item = new Item("a");
        _service.Show(_player, _list, new List(item));

        item.Name = "b";
        _service.Flush();

        _surface.Handles[1].Applied[^1].Text.ShouldBe("b");
    }

    [Fact]
    public void Slot_without_interaction_should_not_be_clickable()
    {
        var item = new Item("a");
        var view = UiView.Create<List>(ui => ui.Slot(2, x => UiContent.Of(_item, item), interactive: false));
        _service.Show(_player, view, new List());

        _service.Click(_surface.Handles[0].Id);

        _surface.Handles[0].Applied[0].Selectable.ShouldBeFalse();
        item.Clicks.ShouldBe(0);
    }

    [Fact]
    public void Slot_should_show_only_what_fits()
    {
        var view = UiView.Create<List>(ui => ui.Slot(1, x => UiContent.Of(_item, new Item("a"))));

        _service.Show(_player, view, new List());

        _surface.Handles.Count.ShouldBe(1);
        _surface.Handles[0].Applied[0].Visible.ShouldBeTrue();
    }

    private sealed class List(params Item[] items)
    {
        public IReadOnlyList<Item> Items { get; } = items;
    }

    private sealed class Item(string name) : UiViewModel
    {
        private string _name = name;

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public int Clicks { get; set; }
    }
}

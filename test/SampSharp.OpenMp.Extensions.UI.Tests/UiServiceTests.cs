using Moq;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.SAMP.UI.Tests;

public class UiServiceTests
{
    private readonly FakeSurface _surface = new();
    private readonly UiService _service;
    private readonly Player _player = new Mock<Player>(MockBehavior.Loose, null!, default(SampSharp.OpenMp.Core.Api.IPlayer)).Object;

    private static readonly UiView<Model> _view = UiView.Create<Model>(ui => ui
        .Text(new UiRect(0, 0, 100, 10), (Func<Model, string>)(m => m.Name))
        .Button(new UiRect(0, 20, 100, 20), "Add", x => x.Model.Count++, Color.Blue));

    public UiServiceTests()
    {
        _service = new UiService(_surface);
    }

    [Fact]
    public void Show_should_apply_all_primitives()
    {
        _service.Show(_player, _view, new Model());

        _surface.Handles.Count.ShouldBe(3);
        _surface.Handles.ShouldAllBe(x => x.Applied.Count == 1);
    }

    [Fact]
    public void Flush_should_apply_only_changed_primitives()
    {
        var model = new Model();
        _service.Show(_player, _view, model);

        model.Name = "b";
        model.Name = "c";
        _surface.Handles[0].Applied.Count.ShouldBe(1);
        _service.Flush();

        _surface.Handles[0].Applied.Count.ShouldBe(2);
        _surface.Handles[0].Applied[1].Text.ShouldBe("c");
        _surface.Handles[1].Applied.Count.ShouldBe(1);
    }

    [Fact]
    public void Click_should_invoke_handler_of_clicked_button()
    {
        var model = new Model();
        _service.Show(_player, _view, model);

        _service.Click(_surface.Handles[1].Id);
        _service.Click(_surface.Handles[0].Id);

        model.Count.ShouldBe(1);
    }

    [Fact]
    public void Close_should_destroy_handles_and_stop_listening()
    {
        var model = new Model();
        var instance = _service.Show(_player, _view, model);

        instance.Close();
        model.Name = "b";
        _service.Flush();
        _service.Click(_surface.Handles[1].Id);

        _surface.Handles.ShouldAllBe(x => x.Destroyed && x.Applied.Count == 1);
        model.Count.ShouldBe(0);
    }

    [Fact]
    public void CloseAll_should_close_instances_of_player()
    {
        var instance = _service.Show(_player, _view, new Model());

        _service.CloseAll(_player);

        instance.IsClosed.ShouldBeTrue();
    }

    private sealed class Model : UiViewModel
    {
        private string _name = "a";

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public int Count { get; set; }
    }
}

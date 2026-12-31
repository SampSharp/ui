using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.SAMP.UI.Tests;

public sealed class UiViewStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly FakeSurface _surface = new();
    private readonly Player _player = new Mock<Player>(MockBehavior.Loose, null!, default(SampSharp.OpenMp.Core.Api.IPlayer)).Object;
    private readonly UiFileViewStore _store;

    public UiViewStoreTests()
    {
        _store = new UiFileViewStore(_directory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, true);
        }
    }

    [Fact]
    public void Write_should_add_a_view_in_a_folder()
    {
        _store.GetNames().ShouldBeEmpty();

        _store.Write("shops/main", "{}");
        _store.Write("hud", "[]");

        _store.GetNames().ShouldBe(["hud", "shops/main"]);
        _store.Read("shops/main").ShouldBe("{}");
        _store.Read("shops/other").ShouldBeNull();
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("/root")]
    [InlineData("a//b")]
    [InlineData("C:/x")]
    [InlineData("")]
    public void Write_should_refuse_a_name_which_could_leave_the_directory(string name)
    {
        Should.Throw<ArgumentException>(() => _store.Write(name, "{}"));
    }

    [Fact]
    public void Show_should_find_the_only_view_of_the_model()
    {
        Write("a/first", typeof(Model), "one");
        Write("other", typeof(string), "two");

        Service().Show(_player, new Model());

        _surface.Handles.ShouldHaveSingleItem().Applied[0].Text.ShouldBe("one");
    }

    [Fact]
    public void Show_should_need_a_name_when_the_model_has_several_views()
    {
        Write("first", typeof(Model), "one");
        Write("second", typeof(Model), "two");
        var service = Service();

        Should.Throw<UiDocumentException>(() => service.Show(_player, new Model())).Message.ShouldContain("first, second");
        service.Show(_player, "second", new Model());

        _surface.Handles.ShouldHaveSingleItem().Applied[0].Text.ShouldBe("two");
    }

    [Fact]
    public void Show_should_refuse_a_view_of_another_model()
    {
        Write("other", typeof(string), "two");

        Should.Throw<UiDocumentException>(() => Service().Show(_player, "other", new Model()));
        Should.Throw<UiDocumentException>(() => Service().Show(_player, new Model()));
        Should.Throw<UiDocumentException>(() => Service().Show(_player, "missing", new Model()));
    }

    [Fact]
    public void Resource_store_should_read_the_embedded_views()
    {
        var store = new UiResourceViewStore(GetType().Assembly);

        store.CanWrite.ShouldBeFalse();
        store.GetNames().ShouldBe(["hud", "menus/main"]);
        store.Read("menus/main")!.ShouldContain("embedded");
        store.Read("other").ShouldBeNull();
        Should.Throw<NotSupportedException>(() => store.Write("hud", "{}"));
    }

    [Fact]
    public void Library_should_prefer_the_store_which_was_added_first()
    {
        var library = new UiViewLibrary([_store, new UiResourceViewStore(GetType().Assembly)]);

        library.ModelNames().Keys.Order().ShouldBe(["hud", "menus/main"]);
        library.CanWrite("menus/main").ShouldBeTrue();
        library.CanDelete("menus/main").ShouldBeFalse();

        library.Write("menus/main", "{}");

        _store.Read("menus/main").ShouldBe("{}");
        library.ReadJson("menus/main").ShouldBe("{}");
        library.HasFallback("menus/main").ShouldBeTrue();

        library.Delete("menus/main");

        library.ReadJson("menus/main")!.ShouldContain("embedded");
        Should.Throw<InvalidOperationException>(() => library.Delete("menus/main"));
        Should.Throw<InvalidOperationException>(() => library.Move("menus/main", "other"));
    }

    [Fact]
    public void Library_should_not_write_behind_a_read_only_store()
    {
        var library = new UiViewLibrary([new UiResourceViewStore(GetType().Assembly), _store]);

        library.CanWrite("hud").ShouldBeFalse();
        Should.Throw<InvalidOperationException>(() => library.Write("hud", "{}"));

        library.CanCreate.ShouldBeTrue();
        library.Write("new", "{}");
        _store.Read("new").ShouldBe("{}");
    }

    private UiService Service()
    {
        return new UiService(_surface, new UiViewLibrary([_store]));
    }

    private void Write(string name, Type model, string text)
    {
        _store.Write(name,
            $$"""{ "model": "{{model.FullName}}", "elements": [ { "type": "text", "rect": [0, 0, 10, 10], "text": "{{text}}" } ] }""");
    }

    private sealed class Model;
}

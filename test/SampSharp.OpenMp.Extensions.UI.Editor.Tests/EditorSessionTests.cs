using Moq;
using SampSharp.Entities.SAMP;
using SampSharp.OpenMp.Core.Api;
using Shouldly;
using Xunit;
using DialogResponse = SampSharp.Entities.SAMP.DialogResponse;

namespace SampSharp.Entities.Extensions.UI.Editor.Tests;

public sealed class EditorSessionTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.ui.json");
    private readonly FakeSurface _surface = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly FakeTime _time = new();
    private readonly Mock<Player> _player = new(MockBehavior.Loose, null!, default(IPlayer));
    private readonly UiEditorService _service;
    private Keys _keys;
    private int _upDown;
    private int _leftRight;

    public EditorSessionTests()
    {
        _player.Setup(x => x.Entity).Returns(EntityId.NewEntityId());
        File.WriteAllText(_path, """
            {
              "elements": [
                { "type": "panel", "rect": [100, 100, 50, 50], "color": "#000000" },
                { "type": "button", "rect": [110, 110, 20, 10], "caption": "Go", "click": "Go", "background": "#000000" }
              ]
            }
            """);

        _player.Setup(x => x.GetKeys(out It.Ref<Keys>.IsAny, out It.Ref<int>.IsAny, out It.Ref<int>.IsAny))
            .Callback(new GetKeys((out Keys keys, out int upDown, out int leftRight) =>
            {
                keys = _keys;
                upDown = _upDown;
                leftRight = _leftRight;
            }));

        var environment = new SampSharpEnvironment(GetType().Assembly, default, default, null!, Environments.Development);
        _service = new UiEditorService(_surface, _dialogs, environment, new UiEditorOptions(), _time,
            _surface.Entities);
    }

    [Fact]
    public void Destroying_the_player_should_close_the_editor_without_calls_to_the_player()
    {
        _service.Open(_player.Object, _path, new Model());
        _player.Invocations.Clear();

        _surface.Entities.Destroy(_player.Object.Entity);

        _service.Find(_player.Object).ShouldBeNull();
        _surface.Handles.ShouldAllBe(x => x.Destroyed);
        _player.Verify(x => x.CancelSelectTextDraw(), Times.Never);
        _player.Verify(x => x.ToggleControllable(It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Adjusting_with_the_keys_should_remove_the_highlight_of_the_selection()
    {
        Open();
        _surface.Handles.ShouldContain(x => x.Applied.Last().Color == new Color(255, 255, 255, 40));

        Session.CancelSelection();

        _surface.Handles.Where(x => !x.Destroyed)
            .ShouldNotContain(x => x.Applied.Last().Color == new Color(255, 255, 255, 40));
    }

    [Fact]
    public void Back_while_making_a_component_should_return_to_the_step_before()
    {
        Open();
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("Make component"), null));
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, "row"));
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 0, null));

        _dialogs.Respond(new MessageDialogResponse(DialogResponse.RightButtonOrCancel));
        _dialogs.Dialog.ShouldBeOfType<ListDialog>();

        _dialogs.Respond(new ListDialogResponse(DialogResponse.RightButtonOrCancel, -1, null));
        _dialogs.Dialog.ShouldBeOfType<InputDialog>();

        _dialogs.Respond(new InputDialogResponse(DialogResponse.RightButtonOrCancel, string.Empty));
        _dialogs.Dialog.ShouldBeOfType<TablistDialog>();
    }

    [Fact]
    public void Inline_should_put_the_elements_of_a_component_back_in_the_view()
    {
        File.WriteAllText(_path, """
            {
              "elements": [ { "type": "include", "rect": [10, 20, 50, 15], "component": "row", "parameters": { "color": "#FF0000" } } ],
              "components": { "row": { "parameters": { "color": "#000000" },
                "elements": [ { "type": "panel", "rect": [1, 2, 30, 5], "color": "{$color}" } ] } }
            }
            """);
        Open();
        ClickButton("Edit");

        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("Inline"), null));
        _dialogs.Dialog.ShouldBeOfType<MessageDialog>();
        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));
        Save();

        var element = UiDocument.Parse(File.ReadAllText(_path)).Elements.ShouldHaveSingleItem();
        element.Type.ShouldBe("panel");
        element.Color.ShouldBe("#FF0000");
        string.Join(" ", element.Rect!).ShouldBe("11 22 30 5");
    }

    private delegate void GetKeys(out Keys keys, out int upDown, out int leftRight);

    private EditorSession Session => _service.Find(_player.Object)!;

    public void Dispose()
    {
        File.Delete(_path);
    }

    [Fact]
    public void Open_should_not_make_buttons_of_the_view_clickable()
    {
        Open();

        // The background of the button is the second primitive of the preview.
        _surface.Handles[1].Applied[0].Selectable.ShouldBeFalse();
    }

    [Theory]
    [InlineData(Keys.Sprint, 128, 110f, 100f, 50f)]
    [InlineData((Keys)0, 65408, 99f, 100f, 50f)]
    [InlineData((Keys)0, -128, 99f, 100f, 50f)]
    [InlineData(Keys.Walk, 128, 100f, 100f, 51f)]
    [InlineData(Keys.Crouch, 128, 100.1f, 100f, 50f)]
    public void Tick_should_move_or_resize_selection(Keys keys, int leftRight, float x, float y, float width)
    {
        Open();
        Session.CancelSelection();
        _keys = keys;
        _leftRight = leftRight;

        Session.Tick();
        Save();

        File.ReadAllText(_path).ShouldContain(FormattableString.Invariant($"\"rect\":[{x},{y},{width},50]"));
    }

    [Fact]
    public void Mover_should_change_the_size_of_the_letters_of_a_text()
    {
        File.WriteAllText(_path, """{ "elements": [ { "type": "text", "rect": [10, 10, 50, 12], "text": "a" } ] }""");
        Open();
        ClickButton("Adjust");

        ClickButton("Move");
        ClickButton("Size");
        ClickButton("Up");
        ClickButton("Right");
        ClickButton("Right");
        ClickButton("Done");
        Save();

        File.ReadAllText(_path).ShouldContain("\"height\":13,\"letterWidth\":15");
        File.ReadAllText(_path).ShouldContain("\"rect\":[10,10,50,12]");
    }

    [Fact]
    public void Tick_should_change_the_size_of_the_letters_while_jump_is_held()
    {
        File.WriteAllText(_path, """{ "elements": [ { "type": "text", "rect": [10, 10, 50, 12], "text": "a" } ] }""");
        Open();
        Session.CancelSelection();
        _keys = Keys.Jump;
        _leftRight = -128;

        Session.Tick();
        Save();

        File.ReadAllText(_path).ShouldContain("\"letterWidth\":11");
    }

    [Fact]
    public void Tick_should_wait_before_repeating()
    {
        Open();
        Session.CancelSelection();
        _upDown = 128;

        Session.Tick();
        Session.Tick();
        _time.Now += TimeSpan.FromMilliseconds(400);
        Session.Tick();
        Save();

        File.ReadAllText(_path).ShouldContain("[100,102,50,50]");
    }

    [Fact]
    public void Tick_should_return_to_cursor_on_enter()
    {
        Open();
        Session.CancelSelection();

        Session.Tick();
        _keys = Keys.SecondaryAttack;
        Session.Tick();

        Session.Mode.ShouldBe(EditorMode.Cursor);
    }

    [Fact]
    public void Edit_should_keep_the_document_when_the_change_is_invalid()
    {
        Open();
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("color"), null));

        ClickButton("Custom");
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, "red"));

        // The error stays open until it is answered.
        Session.Mode.ShouldBe(EditorMode.Dialog);
        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));
        Session.Mode.ShouldBe(EditorMode.Cursor);
        Save();
        File.ReadAllText(_path).ShouldContain("\"color\":\"#000000\"");
    }

    [Fact]
    public void Edit_should_offer_the_click_methods_as_a_list()
    {
        Open();
        ClickButton(">");
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("on click"), null));

        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 1, null));
        Save();

        File.ReadAllText(_path).ShouldContain("\"click\":\"Stop\"");
    }

    [Fact]
    public void Edit_should_show_the_properties_as_a_table_with_colors_in_their_color()
    {
        Open();
        ClickButton(">");
        ClickButton("Edit");

        var table = _dialogs.Dialog.ShouldBeOfType<TablistDialog>();
        table.Header!.Columns.ShouldBe(["Option", "Value"]);
        table.ShouldContain(x => x.Columns[1].StartsWith('{') && x.Columns[1].Contains("}#"));

        // Alphabetically, with what is done with components at the bottom.
        var options = table.Select(x => x.Columns[0]).ToList();
        options[^1].ShouldBe("Make component");
        options[..^1].ShouldBe(options[..^1].Order(StringComparer.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(3, "\"font\":\"Pricedown\"")]
    [InlineData(0, "\"caption\":\"Go\",\"click\":\"Go\"")]
    public void Edit_should_offer_the_fonts_as_a_list(int row, string expected)
    {
        Open();
        ClickButton(">");
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("font"), null));

        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, row, null));
        Save();

        var saved = File.ReadAllText(_path);
        saved.ShouldContain(expected);
        saved.Contains("\"font\"").ShouldBe(row != 0);
    }

    [Fact]
    public void Delete_should_remove_the_selected_element_after_confirmation()
    {
        Open();
        ClickButton("Delete");

        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));
        Save();

        File.ReadAllText(_path).ShouldNotContain("panel");
    }

    [Fact]
    public void Undo_and_redo_should_step_through_the_changes_of_the_session()
    {
        Open();
        ClickButton("Delete");
        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));

        ClickButton("Undo");
        Save();
        File.ReadAllText(_path).ShouldContain("panel");

        ClickButton("Redo");
        Save();
        File.ReadAllText(_path).ShouldNotContain("panel");
    }

    [Fact]
    public void Undo_should_revert_a_held_movement_key_at_once()
    {
        Open();
        Session.CancelSelection();
        _upDown = 128;

        Session.Tick();
        _time.Now += TimeSpan.FromMilliseconds(400);
        Session.Tick();
        Save();
        ClickButton("Undo");
        Save();

        File.ReadAllText(_path).ShouldContain("[100,100,50,50]");
    }

    [Fact]
    public void Save_should_keep_the_components()
    {
        File.WriteAllText(_path, """
            {
              "elements": [ { "type": "include", "rect": [10, 10, 50, 10], "component": "row" } ],
              "components": { "row": { "elements": [ { "type": "panel", "rect": [0, 0, 5, 5], "color": "#000000" } ] } }
            }
            """);
        Open();
        ClickButton("Delete");
        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));
        ClickButton("Undo");

        Save();

        var document = UiDocument.Parse(File.ReadAllText(_path));
        document.Elements[0].Component.ShouldBe("row");
        document.Components!["row"].Elements[0].Color.ShouldBe("#000000");
    }

    [Fact]
    public void Open_should_make_every_cell_of_a_list_select_it()
    {
        File.WriteAllText(_path, """
            {
              "elements": [
                { "type": "panel", "rect": [0, 0, 300, 300], "color": "#000000" },
                { "type": "repeat", "rect": [10, 10, 50, 20], "component": "row", "source": "{Items}", "count": 5, "columns": 2 }
              ],
              "components": { "row": { "elements": [ { "type": "panel", "rect": [0, 0, 40, 15], "color": "#000000" } ] } }
            }
            """);

        Open();

        // Two columns and three rows.
        _surface.Handles.Any(x => !x.Destroyed && x.Applied[^1].Selectable && x.Applied[^1].TextSize == new System.Numerics.Vector2(100, 60))
            .ShouldBeTrue();
    }

    [Theory]
    [InlineData("[100,100,50,50]", "[110,110,50,50]")]
    [InlineData("[590,398,50,50]", "[580,388,50,50]")]
    public void Copy_should_duplicate_the_selected_element_on_the_screen(string rect, string expected)
    {
        File.WriteAllText(_path, $$"""{ "elements": [ { "type": "panel", "rect": {{rect}}, "color": "#000000" } ] }""");
        Open();

        ClickButton("Copy");
        Save();

        var saved = File.ReadAllText(_path);
        saved.ShouldContain(rect);
        saved.ShouldContain(expected);
        Session.Selected.ShouldBe(1);
    }

    [Fact]
    public void Edit_component_should_change_the_component_relative_to_its_cell()
    {
        File.WriteAllText(_path, """
            {
              "elements": [ { "type": "repeat", "rect": [100, 50, 60, 20], "component": "row", "source": "{Items}", "count": 2 } ],
              "components": { "row": { "elements": [ { "type": "panel", "rect": [0, 0, 40, 15], "color": "#000000" } ] } }
            }
            """);
        Open();

        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("Edit component"), null));
        ClickButton("Copy");
        ClickButton("Back");
        Save();

        var document = UiDocument.Parse(File.ReadAllText(_path));
        document.Elements.Count.ShouldBe(1);
        document.Components!["row"].Elements.Select(x => string.Join(' ', x.Rect!)).ShouldBe(["0 0 40 15", "10 10 40 15"]);
    }

    [Theory]
    [InlineData(0, "include", null, "[10,20,50,15]")]
    [InlineData(1, "repeat", "{Items}", "[10,20,52,17]")]
    public void Make_component_should_replace_the_element(int use, string type, string? source, string rect)
    {
        File.WriteAllText(_path, """{ "elements": [ { "type": "panel", "rect": [10, 20, 50, 15], "color": "#000000" } ] }""");
        Open();

        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("Make component"), null));
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, "row"));
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, use, null));
        _dialogs.Dialog.ShouldBeOfType<MessageDialog>();
        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));
        Save();

        var document = UiDocument.Parse(File.ReadAllText(_path));
        var element = document.Elements.ShouldHaveSingleItem();
        element.Type.ShouldBe(type);
        element.Source.ShouldBe(source);
        $"[{string.Join(',', element.Rect!)}]".ShouldBe(rect);
        string.Join(' ', document.Components!["row"].Elements[0].Rect!).ShouldBe("0 0 50 15");
    }

    [Fact]
    public void Add_should_offer_the_existing_components()
    {
        File.WriteAllText(_path, """
            {
              "elements": [],
              "components": { "row": { "elements": [ { "type": "panel", "rect": [0, 0, 50, 15], "color": "#000000" } ] } }
            }
            """);
        Open();

        ClickButton("Add");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 6, null));
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 0, null));
        Save();

        var element = UiDocument.Parse(File.ReadAllText(_path)).Elements.ShouldHaveSingleItem();
        element.Type.ShouldBe("include");
        string.Join(' ', element.Rect!).ShouldBe("270 200 50 15");
    }

    [Fact]
    public void Parameters_should_be_made_in_a_component_and_set_per_use()
    {
        File.WriteAllText(_path, """
            {
              "elements": [ { "type": "include", "rect": [10, 10, 50, 15], "component": "row" } ],
              "components": { "row": { "elements": [ { "type": "panel", "rect": [0, 0, 50, 15], "color": "#000000" } ] } }
            }
            """);
        Open();

        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("Edit component"), null));
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("Use parameter"), null));
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 0, null));
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, "accent"));
        ClickButton("Back");
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("$accent"), null));
        ClickColor(Color.FromString("E53935", ColorFormat.RGB));
        ClickButton("Confirm");
        Save();

        var document = UiDocument.Parse(File.ReadAllText(_path));
        document.Components!["row"].Parameters!["accent"].ShouldBe("#000000");
        document.Components["row"].Elements[0].Color.ShouldBe("{$accent}");
        document.Elements[0].Parameters!["accent"].ShouldBe("#E53935");
    }

    [Theory]
    [InlineData("colorpicker", "Recently used")]
    [InlineData("assetpicker", "Search")]
    [InlineData("rotator", "Rotation and zoom")]
    [InlineData("mover", "Position")]
    [InlineData("toolbar", "Delete")]
    public void Open_should_be_able_to_edit_the_view_files_of_the_editor(string view, string text)
    {
        using var stream = typeof(EditorDocument).Assembly.GetManifestResourceStream($"{view}.ui.json")!;
        File.WriteAllText(_path, new StreamReader(stream).ReadToEnd());

        TestMode.UI.EditorSamples.Open(_service, _player.Object, _path, view);

        _surface.Handles.Any(x => !x.Destroyed && x.Applied[^1].Visible && x.Applied[^1].Text == text).ShouldBeTrue();
    }

    // Saving rewrites the file, so it must stay loadable.
    [Theory]
    [InlineData("colorpicker")]
    [InlineData("assetpicker")]
    [InlineData("rotator")]
    [InlineData("mover")]
    [InlineData("toolbar")]
    public void Save_should_keep_the_view_files_of_the_editor(string view)
    {
        using var stream = typeof(EditorDocument).Assembly.GetManifestResourceStream($"{view}.ui.json")!;
        var json = new StreamReader(stream).ReadToEnd();
        File.WriteAllText(_path, json);
        TestMode.UI.EditorSamples.Open(_service, _player.Object, _path, view);

        Save();

        File.ReadAllText(_path).ReplaceLineEndings().ShouldBe(json.ReplaceLineEndings());
    }

    [Fact]
    public void Add_should_remove_the_unused_components()
    {
        File.WriteAllText(_path, """
            {
              "elements": [ { "type": "include", "rect": [0, 0, 10, 10], "component": "outer" } ],
              "components": {
                "outer": { "elements": [ { "type": "include", "rect": [0, 0, 10, 10], "component": "inner" } ] },
                "inner": { "elements": [] },
                "left": { "elements": [] }
              }
            }
            """);
        Open();

        ClickButton("Add");
        // Six types and three components.
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 9, null));
        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));
        Save();

        UiDocument.Parse(File.ReadAllText(_path)).Components!.Keys.ShouldBe(["outer", "inner"]);
    }

    [Fact]
    public void Close_should_ask_before_discarding_changes()
    {
        Open();
        ClickButton("Delete");
        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));

        ClickButton("Close");
        _service.Find(_player.Object).ShouldNotBeNull();
        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));

        _service.Find(_player.Object).ShouldBeNull();
        _surface.Handles.ShouldAllBe(x => x.Destroyed);
    }

    [Fact]
    public void Open_should_not_cancel_the_cursor_of_a_replaced_session()
    {
        Open();

        Open();

        _player.Verify(x => x.CancelSelectTextDraw(), Times.Never);
        Session.Mode.ShouldBe(EditorMode.Cursor);
    }

    [Theory]
    [InlineData(4, "\"type\":\"sprite\"", TextDrawFont.DrawSprite)]
    [InlineData(5, "\"type\":\"previewModel\"", TextDrawFont.PreviewModel)]
    public void Add_should_add_a_sprite_or_model_preview(int row, string expected, TextDrawFont font)
    {
        Open();
        ClickButton("Add");

        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, row, null));
        Save();

        File.ReadAllText(_path).ShouldContain(expected);
        _surface.Handles.Any(x => !x.Destroyed && x.Applied[^1].Visible && x.Applied[^1].Font == font).ShouldBeTrue();
    }

    [Fact]
    public void Edit_should_put_a_box_behind_a_text()
    {
        Open();
        ClickButton("Add");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 1, null));
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("background color"), null));

        ClickButton("Custom");
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, "#00000080"));
        Save();

        File.ReadAllText(_path).ShouldContain("\"box\":\"#00000080\"");
        _surface.Handles.Any(x => !x.Destroyed && x.Applied[^1].BoxColor != null).ShouldBeTrue();
    }

    [Fact]
    public void Color_picker_should_apply_a_swatch_and_offer_it_as_recent()
    {
        Open();
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("color"), null));
        Session.Mode.ShouldBe(EditorMode.ColorPicker);

        ClickColor(Color.FromString("E53935", ColorFormat.RGB));
        Session.Mode.ShouldBe(EditorMode.ColorPicker);
        File.ReadAllText(_path).ShouldNotContain("#E53935");

        ClickButton("Confirm");

        Session.Mode.ShouldBe(EditorMode.Cursor);
        Save();
        File.ReadAllText(_path).ShouldContain("\"color\":\"#E53935\"");

        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("color"), null));
        _surface.Handles.Count(x => !x.Destroyed && x.Applied[^1].Selectable && x.Applied[^1].Color == Color.FromString("E53935", ColorFormat.RGB))
            .ShouldBe(2);
    }

    [Fact]
    public void Edit_should_change_the_letters_of_a_text()
    {
        Open();
        ClickButton("Add");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 1, null));

        SelectProperty("letter width");
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, "18"));
        SelectProperty("proportional spacing");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 2, null));
        SelectProperty("outline and shadow color");
        ClickButton("Custom");
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, "#FF0000"));
        Save();

        File.ReadAllText(_path).ShouldContain("\"letterWidth\":18,\"outlineColor\":\"#FF0000\",\"proportional\":false");
        var text = _surface.Handles.Last(x => !x.Destroyed && x.Applied[^1].Proportional == false).Applied[^1];
        text.LetterSize.X.ShouldBe(0.5f);
        text.OutlineColor.ShouldBe(Color.FromString("FF0000", ColorFormat.RGB));
    }

    [Theory]
    [InlineData(4, "sprite", "ld_beat:ch", "LD_BEAT:chit", "\"sprite\":\"LD_BEAT:chit\"")]
    [InlineData(5, "model", "infernus", null, "\"model\":\"411\"")]
    public void Edit_should_pick_a_sprite_or_model_from_search_results(int type, string property, string term, string? value, string expected)
    {
        Open();
        ClickButton("Add");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, type, null));
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row(property == "sprite" ? "sprite name" : "model ID"), null));
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 0, null));
        _dialogs.Respond(new InputDialogResponse(DialogResponse.LeftButton, term));
        Session.Mode.ShouldBe(EditorMode.AssetPicker);

        var cell = _surface.Handles.First(x => !x.Destroyed && x.Applied[^1].Selectable &&
            (value == null ? x.Applied[^1].Model == 411 : x.Applied[^1].Text == value));
        Session.Click(cell.Id);
        ClickButton("Confirm");
        Save();

        Session.Mode.ShouldBe(EditorMode.Cursor);
        File.ReadAllText(_path).ShouldContain(expected);
    }

    [Fact]
    public void Mover_should_move_and_resize_with_buttons()
    {
        Open();
        ClickButton(">");
        var before = EditorDocument.Load(File.ReadAllText(_path), new Model()).Elements[1].Rect!;
        ClickButton("Adjust");
        Session.Mode.ShouldBe(EditorMode.Mover);

        ClickButton("Step: 1");
        ClickButton("Up");
        ClickButton("Move");
        ClickButton("Step: 10");
        ClickButton("Step: 0.1");
        ClickButton("Up");
        ClickButton("Done");
        Save();

        var after = EditorDocument.Load(File.ReadAllText(_path), new Model()).Elements[1].Rect!;
        after.ShouldBe([before[0], before[1].Value - 10, before[2], before[3].Value - 1]);
    }

    [Theory]
    [InlineData(DialogResponse.LeftButton)]
    [InlineData(DialogResponse.RightButtonOrCancel)]
    public void Mover_should_warn_before_overwriting_a_binding(DialogResponse answer)
    {
        File.WriteAllText(_path,
            """{"elements":[{"type":"panel","rect":[20,30,"{Health}","{Health}"],"color":"#000000"}]}""");
        Open();
        ClickButton("Adjust");
        ClickButton("Move");

        // Only the height is changed, which is bound.
        ClickButton("Up");
        Session.Mode.ShouldBe(EditorMode.Dialog);
        _dialogs.Respond(new MessageDialogResponse(answer));

        Session.Mode.ShouldBe(EditorMode.Mover);
        ClickButton("Done");
        Save();
        File.ReadAllText(_path).ShouldContain(answer == DialogResponse.LeftButton
            ? "\"rect\":[20,30,\"{Health}\",49]"
            : "\"rect\":[20,30,\"{Health}\",\"{Health}\"]");
    }

    [Theory]
    [InlineData(DialogResponse.RightButtonOrCancel, "", "\"rotation\":[15,0,0]")]
    [InlineData(DialogResponse.LeftButton, "30 0 90", "\"rotation\":[30,0,90]")]
    public void Rotator_should_keep_its_values_after_the_custom_input(DialogResponse answer, string text, string expected)
    {
        Open();
        ClickButton("Add");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 5, null));
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("rotation (x y z)"), null));
        ClickButton("+");
        ClickButton("Custom");

        _dialogs.Respond(new InputDialogResponse(answer, text));

        Session.Mode.ShouldBe(EditorMode.Rotator);
        ClickButton("Confirm");
        Save();
        File.ReadAllText(_path).ShouldContain(expected);
    }

    [Fact]
    public void Undo_should_revert_a_confirmed_rotation_and_zoom_at_once()
    {
        Open();
        ClickButton("Add");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 5, null));
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("rotation (x y z)"), null));
        ClickButton("+");
        ClickButton("Confirm");

        ClickButton("Undo");
        Save();

        var saved = File.ReadAllText(_path);
        saved.ShouldContain("previewModel");
        saved.ShouldNotContain("rotation");
        saved.ShouldNotContain("zoom");
    }

    [Fact]
    public void Rotator_should_turn_a_model_preview_after_confirmation()
    {
        Open();
        ClickButton("Add");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, 5, null));
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row("rotation (x y z)"), null));
        Session.Mode.ShouldBe(EditorMode.Rotator);

        ClickButton("+");
        _surface.Handles.Any(x => !x.Destroyed && x.Applied[^1].Rotation.X == 15).ShouldBeTrue();
        ClickButton("Confirm");
        Save();

        File.ReadAllText(_path).ShouldContain("\"rotation\":[15,0,0],\"zoom\":1");
    }

    private void SelectProperty(string caption)
    {
        ClickButton("Edit");
        _dialogs.Respond(new ListDialogResponse(DialogResponse.LeftButton, Row(caption), null));
    }

    // The row of the open table with this text in its first column.
    private int Row(string caption)
    {
        var table = _dialogs.Dialog.ShouldBeOfType<TablistDialog>();
        var row = table.ToList().FindIndex(x => x.Columns[0] == caption);
        row.ShouldBeGreaterThanOrEqualTo(0, caption);
        return row;
    }

    private void ClickColor(Color color)
    {
        Session.Click(_surface.Handles.First(x => !x.Destroyed && x.Applied[^1].Selectable && x.Applied[^1].Color == color).Id);
    }

    private void Open()
    {
        _service.Open(_player.Object, _path, new Model());
    }

    private void Save()
    {
        if (Session.Mode == EditorMode.Adjust)
        {
            _keys = 0;
            _upDown = 0;
            _leftRight = 0;
            Session.Tick();
            _keys = Keys.SecondaryAttack;
            Session.Tick();
        }

        ClickButton("Save");
        _dialogs.Respond(new MessageDialogResponse(DialogResponse.LeftButton));
    }

    // A button of the toolbar is its background, followed by its caption.
    private void ClickButton(string caption)
    {
        var alive = _surface.Handles.Where(x => !x.Destroyed).ToList();
        // The buttons of the preview cannot be clicked, so they are not meant.
        var index = alive.FindIndex(1, x => x.Applied[^1].Text == caption && alive[alive.IndexOf(x) - 1].Applied[^1].Selectable);

        Session.Click(alive[index - 1].Id);
    }

    public sealed class Model
    {
        public float Health { get; } = 50;

        public IReadOnlyList<Model> Items => [this];

        public Action Go => () => { };

        public Action<Player> Stop => _ => { };
    }

    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;

        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }
    }
}

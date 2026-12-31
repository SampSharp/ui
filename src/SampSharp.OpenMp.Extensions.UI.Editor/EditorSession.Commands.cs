namespace SampSharp.Entities.SAMP.UI.Editor;

// What the buttons of the toolbar do to the elements and the file.
internal sealed partial class EditorSession
{
    private void ShowAdd()
    {
        string[] types = ["panel", "text", "progressBar", "button", "sprite", "previewModel"];
        var list = new ListDialog("Add element", "Add", "Back");

        foreach (var type in types)
        {
            list.Add(type);
        }

        ShowList(list, index => TryChange(() => Add(types[index])));
    }

    private void Add(string type)
    {
        UiNumber[] rect = [270, 200, 100, 14];

        var element = type switch
        {
            "panel" => new UiDocumentElement { Type = type, Rect = [270, 200, 100, 60], Color = "#000000A0" },
            "text" => new UiDocumentElement { Type = type, Rect = [270, 200, 100, 10], Text = "Text" },
            "sprite" => new UiDocumentElement { Type = type, Rect = [295, 180, 40, 50], Sprite = "LD_BEAT:chit" },
            "previewModel" => new UiDocumentElement { Type = type, Rect = [270, 170, 100, 100], Model = "411", Background = "#00000080" },
            "progressBar" => new UiDocumentElement
            {
                Type = type, Rect = rect, Value = _document.NumericBinding, Max = 100, Fill = "#FF0000", Background = "#3C0000"
            },
            _ => new UiDocumentElement
            {
                Type = "button", Rect = rect, Caption = "Button", Click = _document.ClickMethod, Background = "#006E00"
            }
        };

        // Each element takes at most two text draws, plus its clickable layer.
        if (_document.Preview.Length + _document.Elements.Count + 3 + EditorViews.ChromeTextDraws > MaxTextDraws)
        {
            throw new UiDocumentException($"A player cannot have more than {MaxTextDraws} text draws.");
        }

        _document.Change(document => document.Elements.Add(element));
        _selected = _document.Elements.Count - 1;
        Render();
    }

    private void ShowDelete()
    {
        if (Element == null)
        {
            return;
        }

        Confirm("Delete", $"Delete the selected {Element.Type}?", "Delete", () =>
        {
            _document.Change(document => document.Elements.RemoveAt(_selected));
            _selected = Math.Max(0, _selected - 1);
        });
    }

    private void RequestSave()
    {
        Confirm("Save", $"Overwrite {Path.GetFileName(_path)}?", "Save", Save);
    }

    private void Save()
    {
        try
        {
            File.WriteAllText(_path, _document.ToJson());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ShowError(e.Message);
            return;
        }

        _document.MarkSaved();
        _player.SendClientMessage(Color.White, $"Saved {Path.GetFileName(_path)}");
        Render();
    }

    private void RequestClose()
    {
        if (!_document.IsModified)
        {
            Close();
            return;
        }

        Confirm("Close", "Discard the unsaved changes?", "Discard", () => Close());
    }

    private void Undo()
    {
        _document.Undo();
        Select(_selected);
    }

    private void Redo()
    {
        _document.Redo();
        Select(_selected);
    }
}

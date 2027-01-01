using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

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

        // A component cannot show itself.
        // A component in a file cannot have components of a view.
        var inFile = _document.IsShared(_document.Scope.Component);
        var components = _document.ComponentNames
            .Where(x => x != _document.Scope.Component && (!inFile || !_document.IsLocal(x)))
            .ToArray();
        foreach (var name in components)
        {
            list.Add($"Component {name}");
        }

        // Not from within a component, as that one may be among them.
        var unused = _document.Scope.Component == null ? _document.UnusedComponents : [];
        if (unused.Count > 0)
        {
            list.Add("Remove unused components");
        }

        ShowList(list, index =>
        {
            if (index < types.Length)
            {
                TryChange(() => Add(types[index]));
                return;
            }

            if (index == types.Length + components.Length)
            {
                Confirm("Remove", $"Remove the unused components {string.Join(", ", unused)}?", "Remove",
                    _document.RemoveUnusedComponents);
                return;
            }

            var name = components[index - types.Length];
            ShowComponentUse(name, source => TryChange(() => AddComponent(name, source)));
        });
    }

    private void AddComponent(string name, string? list)
    {
        const float gap = 2;

        var (width, height) = _document.SizeOf(name);
        var element = list == null
            ? new UiDocumentElement { Type = "include", Component = name, Rect = [270, 200, width, height] }
            : new UiDocumentElement
            {
                Type = "repeat", Component = name, Source = list, Count = 4, Rect = [270, 200, width + gap, height + gap]
            };

        IReadOnlyList<string> missing = [];
        AddElement(element, () => missing = _document.AddComponentUse(element));

        if (missing.Count > 0)
        {
            Explain($"{_document.Scope.Model.Name} has no {string.Join(", ", missing)}. Left empty; choose with Edit.");
        }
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
                Type = type, Rect = [rect[0], rect[1], 100, 10], Value = _document.NumericBinding ?? "50", Max = 100, Fill = "#B40000"
            },
            _ => new UiDocumentElement
            {
                Type = "button", Rect = rect, Caption = "Button", Click = _document.ClickMethod, Background = "#006E00"
            }
        };

        AddElement(element);
    }

    private void AddElement(UiDocumentElement element, Action? add = null)
    {
        // In a component a new element starts in its corner, and fits in it.
        var cell = _document.Scope.Cell;
        if (_document.Scope.Component != null)
        {
            element.Rect = [0, 0, Math.Min(element.Rect![2].Value, cell.Width), Math.Min(element.Rect[3].Value, cell.Height)];
        }

        CheckRoom();
        if (add == null)
        {
            _document.Change(elements => elements.Add(element));
        }
        else
        {
            add();
        }

        _selected = _document.Elements.Count - 1;
        Render();
    }

    private void EnterComponent()
    {
        TryChange(() =>
        {
            _document.Enter(_selected);
            _parents.Push(_selected);
            Select(0);
        });
    }

    private void LeaveComponent()
    {
        _document.Leave();
        _selected = _parents.Pop();
        Render();
    }

    private void Duplicate()
    {
        if (Element == null)
        {
            return;
        }

        TryChange(() =>
        {
            CheckRoom();
            _document.Duplicate(_selected);
            Select(_selected + 1);
        });
    }

    // An element takes at most three text draws, plus its clickable layer. Hidden ones take none.
    private void CheckRoom()
    {
        if (_document.Preview.Count(x => x.Visible) + _document.Elements.Count + 4 + EditorViews.ChromeTextDraws > MaxTextDraws)
        {
            throw new UiDocumentException($"A player cannot have more than {MaxTextDraws} text draws.");
        }
    }

    private void ShowDelete()
    {
        if (Element == null)
        {
            return;
        }

        Confirm("Delete", $"Delete the selected {Element.Type}?", "Delete", () =>
        {
            _document.Change(elements => elements.RemoveAt(_selected));
            _selected = Math.Max(0, _selected - 1);
        });
    }

    private void RequestSave()
    {
        var files = _document.ChangedFiles;
        var also = files.Count == 0
            ? string.Empty
            : $"\nAlso saves {string.Join(", ", files)}, which changes every view that uses it.";

        Confirm("Save", $"Overwrite {_file.Name}?{also}", "Save", Save);
    }

    private void Save()
    {
        try
        {
            // First the files which the view uses.
            _document.SaveFiles();
            _file.Write!(_document.ToJson());
        }
        // Any store can be used, each with its own exceptions.
        catch (Exception e)
        {
            ShowError(e.Message);
            return;
        }

        _document.MarkSaved();
        _player.SendClientMessage(Color.White, $"Saved {_file.Name}");
        Render();
    }

    private void RequestClose()
    {
        if (!_document.IsModified)
        {
            Leave();
            return;
        }

        Confirm("Close", "Discard the unsaved changes?", "Discard", Leave);
    }

    // The player closes the editor, rather than it being replaced or the player disconnecting.
    private void Leave()
    {
        Close();
        _file.Closed?.Invoke();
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

namespace SampSharp.Entities.SAMP.UI.Editor;

// Everything which is typed or confirmed. The text draw cursor is hidden while a dialog is open.
internal sealed partial class EditorSession
{
    // The other fonts are for sprites and models.
    private static readonly string[] _fonts = ["Normal", "Slim", "Pricedown", "Diploma"];
    private static readonly string[] _alignments = ["Left", "Center", "Right"];

    private int _dialog;

    private void ShowDialog<TResponse>(IDialog<TResponse> dialog, Action<TResponse> response) where TResponse : struct
    {
        var id = ++_dialog;

        Mode = EditorMode.Dialog;
        _player.CancelSelectTextDraw();

        _dialogs.Show(_player, dialog, result =>
        {
            if (Mode != EditorMode.Dialog)
            {
                return;
            }

            response(result);

            // Unless the handler opened a next dialog or closed the editor.
            if (Mode == EditorMode.Dialog && id == _dialog)
            {
                EnterCursor();
            }
        });
    }

    private void ShowError(string message)
    {
        ShowDialog(new MessageDialog("Not possible", message, "OK"), _ => { });
    }

    private void TryChange(Action change)
    {
        try
        {
            change();
        }
        catch (UiDocumentException e)
        {
            ShowError(e.Message);
        }
    }

    // How a property is called on screen; the names in the view file are shorter.
    private string Caption(string property)
    {
        return property switch
        {
            "rect" => "position and size",
            "caption" => "button text",
            "color" => Element?.Type switch
            {
                "text" => "text color",
                "sprite" or "previewModel" => "tint color",
                _ => property
            },
            "box" or "background" => "background color",
            "fill" => "bar color",
            "max" => "maximum value",
            "click" => "on click",
            "visible" => "visible when",
            "align" => "text alignment",
            "height" => "letter height",
            "letterWidth" => "letter width",
            "outlineColor" => "outline and shadow color",
            "proportional" => "proportional spacing",
            "outline" => "outline size",
            "shadow" => "shadow size",
            "sprite" => "sprite name",
            "model" => "model ID",
            "rotation" => "rotation (x y z)",
            "vehicleColors" => "vehicle colors",
            _ => property
        };
    }

    // What can be typed for a property.
    private string Format(string property)
    {
        const string color = "#RRGGBB or #RRGGBBAA (the last two digits are the opacity)";

        return property switch
        {
            "rect" => "x y width height, such as 20 100 150 14 (screen: 640 x 448)\nEach value is a number or a {Property}",
            "text" or "caption" => "any text, which may contain {Property} or {Property:format}",
            "color" or "fill" => $"{color}, or a {{Property}}",
            "background" when Element?.Type is "button" => $"{color}, or a {{Property}}",
            "background" or "box" or "outlineColor" => color,
            "value" => "a {Property} which is a number",
            "max" or "height" or "letterWidth" or "zoom" => "a number, such as 12.5",
            "outline" or "shadow" => "a whole number, such as 1",
            "sprite" => "library:name, such as LD_BEAT:chit, which may contain {Property}",
            "model" => "a model ID such as 411, or a {Property}",
            "rotation" => "three angles in degrees: x y z, such as 0 0 90",
            "vehicleColors" => "two color numbers: first second, such as 3 6",
            _ => "text"
        };
    }

    private void ShowProperties()
    {
        if (Element == null)
        {
            return;
        }

        var properties = EditorDocument.Properties(Element);
        var list = new ListDialog($"Edit {Element.Type}", "Edit", "Back");

        foreach (var (name, value) in properties)
        {
            list.Add($"{Caption(name)}: {value}");
        }

        ShowDialog(list, response =>
        {
            if (response.Response == DialogResponse.LeftButton && response.ItemIndex >= 0)
            {
                ShowProperty(properties[response.ItemIndex]);
            }
        });
    }

    private void ShowProperty((string Name, string? Value) property)
    {
        switch (property.Name)
        {
            case "color" or "background" or "fill" or "box" or "outlineColor":
                ShowColorPicker(property);
                return;
            case "sprite" or "model":
                ShowAssetOptions(property);
                return;
            case "rotation" or "zoom":
                ShowRotator();
                return;
            case "click":
                ShowClickMethods(property.Value);
                return;
            case "font":
                ShowOptions(property, "Default", _fonts);
                return;
            case "align":
                ShowOptions(property, "Default", _alignments);
                return;
            case "proportional":
                ShowOptions(property, "Default", ["true", "false"]);
                return;
            case "visible":
                ShowOptions(property, "Always", _document.VisibleBindings);
                return;
        }

        ShowPropertyInput(property);
    }

    // By default the value is applied, and both answers return to the cursor.
    private void ShowPropertyInput((string Name, string? Value) property, Action? back = null, Action<string>? accept = null)
    {
        var dialog = new InputDialog(Caption(property.Name),
            $"Current: {property.Value}\nFormat: {Format(property.Name)}\n{_document.Bindings}\nLeave empty to remove.", "OK", "Back");

        ShowDialog(dialog, response =>
        {
            if (response.Response == DialogResponse.LeftButton)
            {
                var value = response.InputText?.Trim() ?? string.Empty;

                if (accept != null)
                {
                    accept(value);
                    return;
                }

                TryChange(() =>
                {
                    _document.SetProperty(_selected, property.Name, value);
                    Remember(value);
                });
            }
            else
            {
                back?.Invoke();
            }
        });
    }

    private void ShowClickMethods(string? current)
    {
        var methods = _document.ClickMethods;
        if (methods.Count == 0)
        {
            ShowError("The model has no method which a button can call.");
            return;
        }

        var list = new ListDialog("click", "OK", "Back");

        foreach (var method in methods)
        {
            list.Add(method == current ? $"{method} (current)" : method);
        }

        ShowDialog(list, response =>
        {
            if (response.Response == DialogResponse.LeftButton && response.ItemIndex >= 0)
            {
                TryChange(() => _document.SetProperty(_selected, "click", methods[response.ItemIndex]));
            }
        });
    }

    // A list of the values of an optional property. The first row removes it.
    private void ShowOptions((string Name, string? Value) property, string none, IReadOnlyList<string> options)
    {
        var list = new ListDialog(Caption(property.Name), "OK", "Back");

        list.Add(property.Value == null ? $"{none} (current)" : none);

        foreach (var option in options)
        {
            list.Add(option.Equals(property.Value, StringComparison.OrdinalIgnoreCase) ? $"{option} (current)" : option);
        }

        ShowDialog(list, response =>
        {
            if (response.Response == DialogResponse.LeftButton && response.ItemIndex >= 0)
            {
                var value = response.ItemIndex == 0 ? string.Empty : options[response.ItemIndex - 1];
                TryChange(() => _document.SetProperty(_selected, property.Name, value));
            }
        });
    }

    private void ShowAdd()
    {
        string[] types = ["panel", "text", "progressBar", "button", "sprite", "previewModel"];
        var list = new ListDialog("Add element", "Add", "Back");

        foreach (var type in types)
        {
            list.Add(type);
        }

        ShowDialog(list, response =>
        {
            if (response.Response != DialogResponse.LeftButton || response.ItemIndex < 0)
            {
                return;
            }

            TryChange(() => Add(types[response.ItemIndex]));
        });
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
        if (_document.Preview.Length + _document.Elements.Count + 3 + ChromeTextDraws > MaxTextDraws)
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

        ShowDialog(new MessageDialog("Delete", $"Delete the selected {Element.Type}?", "Delete", "Back"), response =>
        {
            if (response.Response == DialogResponse.LeftButton)
            {
                _document.Change(document => document.Elements.RemoveAt(_selected));
                _selected = Math.Max(0, _selected - 1);
            }
        });
    }

    private void RequestSave()
    {
        ShowDialog(new MessageDialog("Save", $"Overwrite {Path.GetFileName(_path)}?", "Save", "Back"), response =>
        {
            if (response.Response == DialogResponse.LeftButton)
            {
                Save();
            }
        });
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

        ShowDialog(new MessageDialog("Close", "Discard the unsaved changes?", "Discard", "Back"), response =>
        {
            if (response.Response == DialogResponse.LeftButton)
            {
                Close();
            }
        });
    }
}

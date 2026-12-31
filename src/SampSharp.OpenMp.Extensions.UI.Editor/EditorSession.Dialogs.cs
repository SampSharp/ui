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

    // A question whose right button goes back without doing anything.
    private void Confirm(string title, string message, string button, Action confirmed)
    {
        ShowDialog(new MessageDialog(title, message, button, "Back"), response =>
        {
            if (response.Response == DialogResponse.LeftButton)
            {
                confirmed();
            }
        });
    }

    private void ShowList(ListDialog list, Action<int> picked)
    {
        ShowDialog(list, response =>
        {
            if (response.Response == DialogResponse.LeftButton && response.ItemIndex >= 0)
            {
                picked(response.ItemIndex);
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

        var hasComponent = Element.Type is "include" or "repeat";
        list.Add(hasComponent ? "Edit component" : "Make component");

        ShowList(list, index =>
        {
            if (index < properties.Count)
            {
                ShowProperty(properties[index]);
            }
            else if (hasComponent)
            {
                EnterComponent();
            }
            else
            {
                ShowComponentName();
            }
        });
    }

    private void ShowComponentName()
    {
        var dialog = new InputDialog("Make component", "Name of the new component:", "OK", "Back");

        ShowDialog(dialog, response =>
        {
            if (response.Response == DialogResponse.LeftButton)
            {
                var name = response.InputText?.Trim() ?? string.Empty;
                ShowComponentUse(name, source => TryChange(() => _document.MakeComponent(_selected, name, source)));
            }
        });
    }

    // Once, or for each item of a list.
    private void ShowComponentUse(string name, Action<string?> picked)
    {
        var lists = _document.Scope.ListBindings;
        var list = new ListDialog($"Show {name}", "OK", "Back");

        list.Add("Once");
        foreach (var binding in lists)
        {
            list.Add($"For each item of {binding}");
        }

        ShowList(list, index => picked(index == 0 ? null : lists[index - 1]));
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
            case "component":
                ShowOptions(property, "None", _document.ComponentNames);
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

        ShowList(list, index => TryChange(() => _document.SetProperty(_selected, "click", methods[index])));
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

        ShowList(list, index =>
        {
            var value = index == 0 ? string.Empty : options[index - 1];
            TryChange(() => _document.SetProperty(_selected, property.Name, value));
        });
    }
}

namespace SampSharp.Entities.SAMP.UI.Editor;

// Everything which is typed or confirmed. The text draw cursor is hidden while a dialog is open.
internal sealed partial class EditorSession
{
    // The other fonts are for sprites and models.
    private static readonly string[] _fonts = ["Normal", "Slim", "Pricedown", "Diploma"];
    private static readonly string[] _alignments = ["Left", "Center", "Right"];
    private static readonly string[] _directions = ["Right", "Left", "Up", "Down"];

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

        IReadOnlyList<(string Name, string? Value)> properties =
        [
            .. EditorDocument.Properties(Element).Concat(_document.ParametersOf(Element))
                .OrderBy(x => Caption(x.Name), StringComparer.OrdinalIgnoreCase)
        ];
        var list = PropertyList($"Edit {Element.Type}", "Edit", properties);

        var actions = ComponentActions(Element);

        foreach (var (name, _) in actions)
        {
            list.Add(name, " ");
        }

        ShowTable(list, index =>
        {
            if (index < properties.Count)
            {
                ShowProperty(properties[index]);
            }
            else
            {
                actions[index - properties.Count].Picked();
            }
        });
    }

    // The rows after the properties.
    private List<(string Name, Action Picked)> ComponentActions(UiDocumentElement element)
    {
        var actions = new List<(string Name, Action Picked)>();

        if (element.Type is not ("include" or "repeat"))
        {
            actions.Add(("Make component", ShowComponentName));
        }
        else if (_document.IsShared(element.Component))
        {
            actions.Add(("Edit shared component", EnterComponent));
        }
        else
        {
            actions.Add(("Edit component", EnterComponent));

            if (element.Component is { } component && _document.CanShare)
            {
                actions.Add(("Move component to file", () => ShowFileName(component)));
            }
        }

        if (_document.Scope.Component != null)
        {
            actions.Add(("Use parameter", ShowParameterProperties));
        }

        return actions;
    }

    private void ShowFileName(string component)
    {
        var dialog = new InputDialog("Move component to file",
            $"Name of the file, such as \"shared/button\". Leave empty to use \"{component}\".", "OK", "Back");

        ShowDialog(dialog, response =>
        {
            if (response.Response == DialogResponse.LeftButton)
            {
                var name = response.InputText?.Trim() ?? string.Empty;
                TryChange(() => _document.Share(component, name.Length == 0 ? component : name));
            }
        });
    }

    private void ShowParameterProperties()
    {
        var candidates = EditorDocument.ParameterCandidates(Element!)
            .OrderBy(x => Caption(x.Name), StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (candidates.Count == 0)
        {
            ShowError("Give a property a value first.");
            return;
        }

        var list = PropertyList("Use parameter", "OK", candidates.Select(x => (x.Name, (string?)x.Value)));

        ShowTable(list, index => ShowParameterName(candidates[index].Name));
    }

    // A column for the property and one for its value. A color is written in that color.
    private TablistDialog PropertyList(string title, string button, IEnumerable<(string Name, string? Value)> properties)
    {
        var list = new TablistDialog(title, button, "Back", "Option", "Value");

        foreach (var (name, value) in properties)
        {
            list.Add(Caption(name), Cell(name, value));
        }

        return list;
    }

    private static string Cell(string name, string? value)
    {
        // An empty column would be skipped.
        if (string.IsNullOrEmpty(value))
        {
            return "-";
        }

        var isColor = EditorDocument.KindOf(name) is "color" or "background" or "fill" or "borderColor" or "box" or "outlineColor";

        if (!isColor || value is not ['#', .. var digits] || digits.Length is not (6 or 8) || !digits.All(char.IsAsciiHexDigit))
        {
            return value;
        }

        // The alpha has no effect in a dialog.
        return Color.FromString(digits[..6], ColorFormat.RGB).ToString(ColorFormat.RGB) + value;
    }

    private void ShowTable(TablistDialog list, Action<int> picked)
    {
        ShowDialog(list, response =>
        {
            if (response.Response == DialogResponse.LeftButton && response.ItemIndex >= 0)
            {
                picked(response.ItemIndex);
            }
        });
    }

    private void ShowParameterName(string property)
    {
        var dialog = new InputDialog("Use parameter", "Name of the new parameter:", "OK", "Back");

        ShowDialog(dialog, response =>
        {
            if (response.Response == DialogResponse.LeftButton)
            {
                TryChange(() => _document.MakeParameter(_selected, property, response.InputText?.Trim() ?? string.Empty));
            }
        });
    }

    // What a value can refer to: for a parameter the model of the component, otherwise that of the elements being edited.
    private EditorScope ScopeOf(string property)
    {
        return property.Contains('$') ? _document.Scope.Enter(Element!, _document.RectOf(Element!)) : _document.Scope;
    }

    private void ShowComponentName()
    {
        var dialog = new InputDialog("Make component", "Name of the new component:", "OK", "Back");

        ShowDialog(dialog, response =>
        {
            if (response.Response == DialogResponse.LeftButton)
            {
                ShowComponentPlace(response.InputText?.Trim() ?? string.Empty);
            }
        });
    }

    // In the view, or in a file of its own so that other views can use it too.
    private void ShowComponentPlace(string name)
    {
        // A component in a file cannot have components of a view.
        var inFile = _document.IsShared(_document.Scope.Component);

        if (inFile || !_document.CanShare)
        {
            ShowNewComponentUse(name, inFile);
            return;
        }

        var list = new ListDialog($"Where to keep {name}", "OK", "Back") { "In this view", "In its own file, for other views too" };
        ShowList(list, index => ShowNewComponentUse(name, index == 1));
    }

    private void ShowNewComponentUse(string name, bool shared)
    {
        ShowComponentUse(name, source => TryChange(() => _document.MakeComponent(_selected, name, source, shared)));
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
        switch (EditorDocument.KindOf(property.Name))
        {
            case "color" or "background" or "fill" or "borderColor" or "box" or "outlineColor":
                ShowColorPicker(property);
                return;
            case "sprite" or "model":
                ShowAssetOptions(property);
                return;
            case "rotation" or "zoom":
                ShowRotator();
                return;
            case "click":
                ShowClickMethods(property);
                return;
            case "font":
                ShowOptions(property, "Default", _fonts);
                return;
            case "align":
                ShowOptions(property, "Default", _alignments);
                return;
            case "direction":
                ShowOptions(property, "Default", _directions);
                return;
            case "proportional":
                ShowOptions(property, "Default", ["true", "false"]);
                return;
            case "visible":
                ShowOptions(property, "Always", ScopeOf(property.Name).VisibleBindings);
                return;
            case "enabled":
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
            $"Current: {property.Value}\nFormat: {Format(EditorDocument.KindOf(property.Name))}\n{ScopeOf(property.Name).Bindings}\n" +
            (property.Name.Contains('$') ? "Leave empty for the default." : "Leave empty to remove."), "OK", "Back");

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

    private void ShowClickMethods((string Name, string? Value) property)
    {
        var current = property.Value;
        var methods = ScopeOf(property.Name).ClickMethods;
        if (methods.Count == 0)
        {
            ShowError("The model has no Action property which a button can call.");
            return;
        }

        var list = new ListDialog("click", "OK", "Back");

        // Only a button needs something to call.
        var optional = property.Name == "click" && Element?.Type != "button";
        if (optional)
        {
            methods = [string.Empty, .. methods];
        }

        foreach (var method in methods)
        {
            var caption = method.Length == 0 ? "None" : method;
            list.Add(method == (current ?? string.Empty) ? $"{caption} (current)" : caption);
        }

        ShowList(list, index => TryChange(() => _document.SetProperty(_selected, property.Name, methods[index])));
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

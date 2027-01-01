using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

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

        var toolbar = Mode is EditorMode.Cursor or EditorMode.Adjust;
        Mode = EditorMode.Dialog;
        _player.CancelSelectTextDraw();

        // The highlight of the selection is not part of the view.
        if (toolbar)
        {
            Render();
        }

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

    // A question whose right button goes back without doing anything, or to the step before.
    private void Confirm(string title, string message, string button, Action confirmed, Action? back = null)
    {
        ShowDialog(new MessageDialog(title, message, button, "Back"), response =>
        {
            if (response.Response == DialogResponse.LeftButton)
            {
                confirmed();
            }
            else
            {
                back?.Invoke();
            }
        });
    }

    private void ShowList(ListDialog list, Action<int> picked, Action? back = null)
    {
        ShowDialog(list, response =>
        {
            if (response.Response == DialogResponse.LeftButton && response.ItemIndex >= 0)
            {
                picked(response.ItemIndex);
            }
            else if (response.Response != DialogResponse.LeftButton)
            {
                back?.Invoke();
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
        Explain("Pick what to change. A grey value in brackets is what applies while nothing is set.");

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

        // The elements of a component with a "source" show another model, so they cannot be moved to the view.
        if (element is { Type: "include", Source: null })
        {
            actions.Add(("Inline", InlineComponent));
        }

        if (_document.Scope.Component != null)
        {
            actions.Add(("Use parameter", ShowParameterProperties));
        }

        return actions;
    }

    private void InlineComponent()
    {
        var message = $"Replace this use of {Element!.Component} by a copy of its elements?\n\n" +
                      "Later changes to the component do not change them. The component itself is kept.";

        Confirm("Inline", message, "Inline", () => TryChange(() => _document.Inline(_selected)));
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
            list.Add(Caption(name), Cell(name, value, DefaultOf(Element!.Type!, name)));
        }

        return list;
    }

    private static string Cell(string name, string? value, string? fallback)
    {
        if (string.IsNullOrEmpty(value))
        {
            // What applies without a value is grey. An empty column would be skipped.
            return fallback == null ? "-" : $"{{999999}}({fallback})";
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
        AskComponentName(string.Empty);
    }

    // Back goes to the step before, which for the name is the table of the properties.
    private void AskComponentName(string previous)
    {
        var dialog = new InputDialog("Make component",
            $"A component is a part of a view which can be used more than once.\nThe selected {Element!.Type} becomes one and looks the same.\n\n" +
            (previous.Length == 0 ? "Name of the new component:" : $"Name of the new component, or empty to keep {previous}:"),
            "Next", "Back");

        ShowDialog(dialog, response =>
        {
            if (response.Response == DialogResponse.LeftButton)
            {
                var name = response.InputText?.Trim() ?? string.Empty;
                name = name.Length == 0 ? previous : name;

                if (name.Length == 0)
                {
                    AskComponentName(previous);
                    return;
                }

                ShowComponentPlace(name);
            }
            else
            {
                ShowProperties();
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
            ShowNewComponentUse(name, inFile, () => AskComponentName(name));
            return;
        }

        var list = new ListDialog($"Where to keep {name}", "Next", "Back") { "In this view", "In its own file, for other views too" };
        Explain("A component in its own file can be used by other views too.");
        ShowList(list, index => ShowNewComponentUse(name, index == 1, () => ShowComponentPlace(name)),
            () => AskComponentName(name));
    }

    private void ShowNewComponentUse(string name, bool shared, Action back)
    {
        // Without lists the step of the use is skipped, also on the way back.
        var beforeConfirm = _document.Scope.ListBindings.Count == 0 ? back : () => ShowNewComponentUse(name, shared, back);

        ShowComponentUse(name, source => ConfirmComponent(name, shared, source, beforeConfirm), back);
    }

    private void ConfirmComponent(string name, bool shared, string? source, Action back)
    {
        var message = $"Element: {Element!.Type}\nComponent: {name}\nKept: {(shared ? "in its own file" : "in this view")}\n" +
                      $"Shown: {(source == null ? "once" : $"for each item of {source}")}\n\nMake this component?";

        Confirm("Make component", message, "Make",
            () => TryChange(() => _document.MakeComponent(_selected, name, source, shared)), back);
    }

    // Once, or for each item of a list.
    private void ShowComponentUse(string name, Action<string?> picked, Action? back = null)
    {
        var lists = _document.Scope.ListBindings;
        // Without lists there is nothing to choose.
        if (lists.Count == 0)
        {
            picked(null);
            return;
        }

        var list = new ListDialog($"Show {name}", "OK", "Back");
        Explain("Show the component once, or once for each item of a list of the model.");

        list.Add("Once");
        foreach (var binding in lists)
        {
            list.Add($"For each item of {binding}");
        }

        ShowList(list, index => picked(index == 0 ? null : lists[index - 1]), back);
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
            case "proportional" or "compact":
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
            $"{Sentence(property.Name)}\n\nCurrent: {property.Value}\nFormat: {Format(EditorDocument.KindOf(property.Name))}\n{ScopeOf(property.Name).Bindings}\n" +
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
        ExplainInChat(property.Name);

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
        ExplainInChat(property.Name);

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

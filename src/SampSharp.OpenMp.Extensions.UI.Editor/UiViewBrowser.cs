using System.Text.Json;

namespace SampSharp.Entities.SAMP.UI.Editor;

// Lets a player walk through the folders of the view store, open a view and create new ones.
internal sealed class UiViewBrowser(
    Player player,
    IDialogService dialogs,
    UiViewLibrary views,
    UiModels models,
    Action<string, Action> edit)
{
    public void Show(string folder = "")
    {
        IReadOnlyDictionary<string, string?> all;
        try
        {
            all = views.ModelNames();
        }
        catch (Exception e)
        {
            ShowError(e.Message, null);
            return;
        }

        var prefix = folder.Length == 0 ? string.Empty : folder + "/";
        var inside = all.Keys.Where(x => x.StartsWith(prefix, StringComparison.Ordinal)).Select(x => x[prefix.Length..]).ToList();

        var rows = new List<(string Text, Action Picked)>();

        if (folder.Length > 0)
        {
            var parent = folder.Contains('/') ? folder[..folder.LastIndexOf('/')] : string.Empty;
            rows.Add(("..", () => Show(parent)));
        }

        foreach (var sub in inside.Where(x => x.Contains('/')).Select(x => x[..x.IndexOf('/')]).Distinct().Order(StringComparer.OrdinalIgnoreCase))
        {
            rows.Add(($"{sub}/", () => Show(prefix + sub)));
        }

        foreach (var name in inside.Where(x => !x.Contains('/')).Order(StringComparer.OrdinalIgnoreCase))
        {
            var full = prefix + name;
            var model = models.Find(all[full]);
            rows.Add(($"{name} ({model?.Name ?? "unknown model"})", () => Edit(full, folder)));
        }

        rows.Add(("New view", () => ShowModels(folder)));

        ShowList($"Views: /{folder}", rows, null);
    }

    private void Edit(string name, string folder)
    {
        try
        {
            edit(name, () => Show(folder));
        }
        catch (Exception e)
        {
            ShowError(e.Message, () => Show(folder));
        }
    }

    // A new view needs a model, which decides what it can show.
    private void ShowModels(string folder)
    {
        if (models.Types.Count == 0)
        {
            ShowError("There are no view models. Mark a class with [UiModel].", () => Show(folder));
            return;
        }

        var rows = models.Types.Select(x => (x.Name, (Action)(() => ShowName(folder, x)))).ToList();
        ShowList("Model of the new view", rows, () => Show(folder));
    }

    private void ShowName(string folder, Type model)
    {
        var where = folder.Length == 0 ? string.Empty : $" in /{folder}";
        var dialog = new InputDialog($"New {model.Name} view",
            $"Name{where}, such as \"main\". With \"/\" the view is put in a folder, such as \"shops/main\".", "Create", "Back");

        dialogs.Show(player, dialog, response =>
        {
            if (response.Response != DialogResponse.LeftButton)
            {
                ShowModels(folder);
                return;
            }

            Create(folder, model, response.InputText?.Trim() ?? string.Empty);
        });
    }

    private void Create(string folder, Type model, string input)
    {
        var name = folder.Length == 0 ? input : $"{folder}/{input}";

        try
        {
            if (!UiViewName.IsValid(name))
            {
                ShowError("A name consists of letters, digits, spaces, \"_\" and \"-\".", () => ShowName(folder, model));
                return;
            }

            if (views.Store.Read(name) != null)
            {
                ShowError($"There already is a view \"{name}\".", () => ShowName(folder, model));
                return;
            }

            views.Write(name, $"{{\n  \"model\": {JsonSerializer.Serialize(model.FullName)},\n  \"elements\": [\n  ]\n}}\n");
        }
        catch (Exception e)
        {
            ShowError(e.Message, () => Show(folder));
            return;
        }

        Edit(name, name.Contains('/') ? name[..name.LastIndexOf('/')] : string.Empty);
    }

    // The right button goes back, or closes the browser.
    private void ShowList(string title, List<(string Text, Action Picked)> rows, Action? back)
    {
        var list = new ListDialog(title, "OK", back == null ? "Close" : "Back");

        foreach (var (text, _) in rows)
        {
            list.Add(text);
        }

        dialogs.Show(player, list, response =>
        {
            if (response.Response != DialogResponse.LeftButton)
            {
                back?.Invoke();
            }
            else if (response.ItemIndex >= 0 && response.ItemIndex < rows.Count)
            {
                rows[response.ItemIndex].Picked();
            }
        });
    }

    private void ShowError(string message, Action? then)
    {
        dialogs.Show(player, new MessageDialog("Not possible", message, "OK"), _ => then?.Invoke());
    }
}

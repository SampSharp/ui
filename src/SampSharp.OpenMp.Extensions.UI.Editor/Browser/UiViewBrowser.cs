using System.Globalization;
using System.Text.Json;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

// Lets a player walk through the folders of the view store, open a view and create new ones.
internal sealed class UiViewBrowser(
    Player player,
    IDialogService dialogs,
    UiViewLibrary views,
    UiModels models,
    Action<string, Action> edit)
{
    private const string InvalidName = "A name consists of letters, digits, spaces, \"_\" and \"-\", with \"/\" between the folders.";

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

        var rows = new List<(string Text, string Info, Action Picked)>();

        if (folder.Length > 0)
        {
            var parent = folder.Contains('/') ? folder[..folder.LastIndexOf('/')] : string.Empty;
            rows.Add(("..", " ", () => Show(parent)));
        }

        foreach (var sub in inside.Where(x => x.Contains('/')).Select(x => x[..x.IndexOf('/')]).Distinct().Order(StringComparer.OrdinalIgnoreCase))
        {
            var count = inside.Count(x => x.StartsWith(sub + "/", StringComparison.Ordinal));
            rows.Add(($"{sub}/", count == 1 ? "1 view" : $"{count} views", () => Show(prefix + sub)));
        }

        foreach (var name in inside.Where(x => !x.Contains('/')).Order(StringComparer.OrdinalIgnoreCase))
        {
            var full = prefix + name;
            var model = models.Find(all[full]);
            var info = model?.Name ?? (all[full] == null && views.IsComponent(full) ? "component" : "unknown model");
            rows.Add((name, info, () => ShowView(full, folder)));
        }

        if (views.CanCreate)
        {
            rows.Add(("New view", " ", () => ShowModels(folder)));
        }

        ShowList($"Views: /{folder}", "Name", "Model", rows, null);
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

    private void ShowView(string name, string folder)
    {
        // A component is edited from a view which shows it, as that gives it a model.
        var component = views.IsComponent(name);
        var edit = views.CanWrite(name) ? "Edit" : "Open (read-only)";
        var list = new ListDialog(name, "OK", "Back") { component ? "Used by" : edit };

        if (views.CanDelete(name))
        {
            list.Add("Move/rename");
            list.Add("Delete");
        }

        dialogs.Show(player, list, response =>
        {
            if (response.Response != DialogResponse.LeftButton)
            {
                Show(folder);
                return;
            }

            switch (response.ItemIndex)
            {
                case 0 when component:
                    ShowUsers(name, folder);
                    break;
                case 0:
                    Edit(name, folder);
                    break;
                case 1 when !IsNeeded(name, folder):
                    ShowMove(name, folder);
                    break;
                case 2 when !IsNeeded(name, folder):
                    ConfirmDelete(name, folder);
                    break;
            }
        });
    }

    private void ShowUsers(string name, string folder)
    {
        var users = views.UsersOf(name);
        var message = users.Count == 0
            ? "No view uses this component. Add it to one with \"Add\" in the editor."
            : $"Used by {string.Join(", ", users)}.\nEdit the component from one of them.";

        dialogs.Show(player, new MessageDialog(name, message, "OK"), _ => ShowView(name, folder));
    }

    // Moving or removing the file of a component would break the views which use it, unless another one takes its place.
    private bool IsNeeded(string name, string folder)
    {
        var users = views.HasFallback(name) ? [] : views.UsersOf(name);

        if (users.Count == 0)
        {
            return false;
        }

        ShowError($"\"{name}\" is used by {string.Join(", ", users)}.", () => ShowView(name, folder));
        return true;
    }

    private void ShowMove(string name, string folder)
    {
        var fallback = views.HasFallback(name) ? "\nAnother version of this view then appears under the old name." : string.Empty;
        var dialog = new InputDialog("Move/rename",
            $"\"{name}\"\nNew name, such as \"main\" or \"shops/main\". Start with \"/\" for a path from the root; \"..\" goes up a folder.{fallback}",
            "Move", "Back");

        dialogs.Show(player, dialog, response =>
        {
            if (response.Response != DialogResponse.LeftButton)
            {
                ShowView(name, folder);
                return;
            }

            var target = UiViewName.Resolve(folder, response.InputText?.Trim() ?? string.Empty);
            if (target == null)
            {
                ShowError(InvalidName, () => ShowMove(name, folder));
                return;
            }

            try
            {
                views.Move(name, target);
            }
            catch (Exception e)
            {
                ShowError(e.Message, () => ShowMove(name, folder));
                return;
            }

            Show(target.Contains('/') ? target[..target.LastIndexOf('/')] : string.Empty);
        });
    }

    private void ConfirmDelete(string name, string folder)
    {
        var fallback = views.HasFallback(name) ? "\nAnother version of this view then appears again." : string.Empty;
        var confirm = new MessageDialog("Delete", $"Delete the view \"{name}\"? This cannot be undone.{fallback}", "Delete", "Back");

        dialogs.Show(player, confirm, response =>
        {
            if (response.Response != DialogResponse.LeftButton)
            {
                ShowView(name, folder);
                return;
            }

            try
            {
                views.Delete(name);
                Show(Existing(folder));
            }
            catch (Exception e)
            {
                ShowError(e.Message, () => Show(folder));
            }
        });
    }

    // The folder, or the nearest one above it which still has views.
    private string Existing(string folder)
    {
        var names = views.ModelNames().Keys;

        while (folder.Length > 0 && !names.Any(x => x.StartsWith(folder + "/", StringComparison.Ordinal)))
        {
            folder = folder.Contains('/') ? folder[..folder.LastIndexOf('/')] : string.Empty;
        }

        return folder;
    }

    // A new view needs a model, which decides what it can show.
    private void ShowModels(string folder)
    {
        if (models.Types.Count == 0)
        {
            ShowError("There are no view models. Mark a class with [UiModel].", () => Show(folder));
            return;
        }

        var used = views.ModelNames().Values.ToList();
        var rows = models.Types
            .Select(x => (x.Name, used.Count(name => name == x.FullName).ToString(CultureInfo.InvariantCulture),
                (Action)(() => ShowName(folder, x))))
            .ToList();
        ShowList("Model of the new view", "Model", "Views", rows, () => Show(folder));
    }

    private void ShowName(string folder, Type model)
    {
        var where = folder.Length == 0 ? string.Empty : $" in /{folder}";
        var dialog = new InputDialog($"New {model.Name} view",
            $"Name{where}, such as \"main\" or \"shops/main\". Start with \"/\" for a path from the root; \"..\" goes up a folder.",
            "Create", "Back");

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
        var name = UiViewName.Resolve(folder, input);

        try
        {
            if (name == null)
            {
                ShowError(InvalidName, () => ShowName(folder, model));
                return;
            }

            if (views.ReadJson(name) != null)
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
    private void ShowList(string title, string first, string second, List<(string Text, string Info, Action Picked)> rows, Action? back)
    {
        var list = new TablistDialog(title, "OK", back == null ? "Close" : "Back", first, second);

        foreach (var (text, info, _) in rows)
        {
            list.Add(text, info);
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

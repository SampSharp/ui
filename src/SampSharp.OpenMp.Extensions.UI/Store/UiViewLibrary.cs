namespace SampSharp.Entities.Extensions.UI;

// The views of the stores, by their model. A store takes precedence over the ones which were registered after it.
internal sealed class UiViewLibrary(IEnumerable<IUiViewStore>? stores = null, SampSharpEnvironment? environment = null)
{
    private readonly IUiViewStore[] _stores = [.. stores ?? []];

    // While developing the files can change at any time, so nothing is kept.
    private readonly bool _cached = !string.Equals(environment?.EnvironmentName, Environments.Development, StringComparison.OrdinalIgnoreCase);
    private readonly Dictionary<(Type Model, string Name), object> _views = [];
    private Dictionary<string, string?>? _models;

    private IUiViewStore[] Stores => _stores.Length > 0
        ? _stores
        : throw new InvalidOperationException(
            "There is no place for views. Add one with AddUiViewFiles or AddUiViewResources, or register an IUiViewStore.");

    // Whether there is a store in which a new view can be made.
    public bool CanCreate => Stores.Any(x => x.CanWrite);

    public void EnsureStore()
    {
        _ = Stores;
    }

    public string? ReadJson(string name)
    {
        return Stores.Select(x => x.Read(name)).FirstOrDefault(x => x != null);
    }

    public bool CanWrite(string name)
    {
        return WriterFor(name) != null;
    }

    // Also whether it can be moved.
    public bool CanDelete(string name)
    {
        return Holder(name)?.CanWrite == true;
    }

    // Whether another version of the view appears once the one which is used is gone.
    public bool HasFallback(string name)
    {
        return Stores.Count(x => x.Read(name) != null) > 1;
    }

    // The component in a file of its own, or null if there is no such file.
    public UiDocumentComponent? ReadComponent(string name)
    {
        if (_stores.Length == 0 || !UiViewName.IsValid(name) || ReadJson(name) is not { } json)
        {
            return null;
        }

        try
        {
            return UiDocumentComponent.Parse(json);
        }
        catch (UiDocumentException e)
        {
            throw new UiDocumentException($"\"{name}\" cannot be used as a component. {e.Message}", e);
        }
    }

    // The files which can be used as a component: those which are not a view of a model.
    public IReadOnlyList<string> ComponentFiles()
    {
        return _stores.Length == 0
            ? []
            : [.. ModelNames().Where(x => x.Value == null && IsComponent(x.Key)).Select(x => x.Key).Order(StringComparer.OrdinalIgnoreCase)];
    }

    public bool IsComponent(string name)
    {
        try
        {
            return ReadComponent(name) != null;
        }
        catch (UiDocumentException)
        {
            return false;
        }
    }

    // The views and component files which show the component of a file.
    public IReadOnlyList<string> UsersOf(string name)
    {
        return
        [
            .. ModelNames().Where(x => x.Key != name && Uses(x.Key, x.Value, name)).Select(x => x.Key).Order(StringComparer.OrdinalIgnoreCase)
        ];
    }

    private bool Uses(string view, string? model, string component)
    {
        var json = ReadJson(view)!;

        try
        {
            if (model == null && IsComponent(view))
            {
                return UiDocumentComponent.Parse(json).Elements.Any(x => x.Component == component);
            }

            var document = UiDocument.Parse(json);

            // A component in the view itself takes precedence over the file.
            return document.Components?.ContainsKey(component) != true &&
                   document.Elements.Concat(document.Components?.Values.SelectMany(x => x.Elements) ?? [])
                       .Any(x => x.Component == component);
        }
        catch (UiDocumentException)
        {
            return false;
        }
    }

    public UiView<TModel> Get<TModel>(string? name) where TModel : class
    {
        name ??= NameFor(typeof(TModel));

        if (_views.TryGetValue((typeof(TModel), name), out var cached))
        {
            return (UiView<TModel>)cached;
        }

        var document = Read(name);
        if (document.Model != null && document.Model != typeof(TModel).FullName)
        {
            throw new UiDocumentException($"View \"{name}\" is a view of '{document.Model}', not of '{typeof(TModel).FullName}'.");
        }

        document.AddShared(ReadComponent);
        var view = UiDocumentLoader<TModel>.Load(document);

        if (_cached)
        {
            _views[(typeof(TModel), name)] = view;
        }

        return view;
    }

    public UiDocument Read(string name)
    {
        return UiDocument.Parse(ReadJson(name) ?? throw new UiDocumentException($"There is no view \"{name}\"."));
    }

    // The full name of the model of each view; null for a file which cannot be read.
    public IReadOnlyDictionary<string, string?> ModelNames()
    {
        if (_models != null)
        {
            return _models;
        }

        var models = Stores.SelectMany(x => x.GetNames()).Distinct(StringComparer.Ordinal).ToDictionary(x => x, ModelName);

        if (_cached)
        {
            _models = models;
        }

        return models;
    }

    public bool HasViewOf(Type model)
    {
        return _stores.Length > 0 && ModelNames().Values.Contains(model.FullName);
    }

    public void Write(string name, string json)
    {
        var writer = WriterFor(name) ?? throw new InvalidOperationException($"View \"{name}\" is read-only.");

        writer.Write(name, json);
        Forget();
    }

    public void Delete(string name)
    {
        Removable(name).Delete(name);
        Forget();
    }

    // The new name must not be taken, also not with other casing, as a store can ignore that.
    public void Move(string from, string to)
    {
        var json = ReadJson(from) ?? throw new UiDocumentException($"There is no view \"{from}\".");

        if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase) || ReadJson(to) != null)
        {
            throw new UiDocumentException($"There already is a view \"{to}\".");
        }

        var store = Removable(from);
        store.Write(to, json);
        store.Delete(from);
        Forget();
    }

    // The store from which the view is read.
    private IUiViewStore? Holder(string name)
    {
        return Stores.FirstOrDefault(x => x.Read(name) != null);
    }

    // The store which has the view, or else one which takes precedence over it.
    private IUiViewStore? WriterFor(string name)
    {
        var holder = Holder(name);

        return holder?.CanWrite == true ? holder : Stores.TakeWhile(x => x != holder).FirstOrDefault(x => x.CanWrite);
    }

    private IUiViewStore Removable(string name)
    {
        var holder = Holder(name);

        return holder?.CanWrite == true ? holder : throw new InvalidOperationException($"View \"{name}\" is read-only.");
    }

    private void Forget()
    {
        _views.Clear();
        _models = null;
    }

    private string NameFor(Type model)
    {
        var names = ModelNames().Where(x => x.Value == model.FullName).Select(x => x.Key).ToArray();

        return names.Length switch
        {
            1 => names[0],
            0 => throw new UiDocumentException($"There is no view of '{model.Name}'."),
            _ => throw new UiDocumentException($"There are several views of '{model.Name}': {string.Join(", ", names)}. Give a name.")
        };
    }

    private string? ModelName(string name)
    {
        try
        {
            return Read(name).Model;
        }
        catch (UiDocumentException)
        {
            return null;
        }
    }
}

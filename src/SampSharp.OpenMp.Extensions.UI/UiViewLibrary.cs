namespace SampSharp.Entities.SAMP.UI;

// The views of the store, by their model.
internal sealed class UiViewLibrary(IUiViewStore? store = null, SampSharpEnvironment? environment = null)
{
    // While developing the files can change at any time, so nothing is kept.
    private readonly bool _cached = !string.Equals(environment?.EnvironmentName, Environments.Development, StringComparison.OrdinalIgnoreCase);
    private readonly Dictionary<(Type Model, string Name), object> _views = [];
    private Dictionary<string, string?>? _models;

    public IUiViewStore Store => store ?? throw new InvalidOperationException(
        "There is no place for views. Add one with AddUiViewFiles, or register an IUiViewStore.");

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

        var view = UiDocumentLoader<TModel>.Load(document);

        if (_cached)
        {
            _views[(typeof(TModel), name)] = view;
        }

        return view;
    }

    public UiDocument Read(string name)
    {
        return UiDocument.Parse(Store.Read(name) ?? throw new UiDocumentException($"There is no view \"{name}\"."));
    }

    // The full name of the model of each view; null for a file which cannot be read.
    public IReadOnlyDictionary<string, string?> ModelNames()
    {
        if (_models != null)
        {
            return _models;
        }

        var models = Store.GetNames().ToDictionary(x => x, ModelName);

        if (_cached)
        {
            _models = models;
        }

        return models;
    }

    public bool HasViewOf(Type model)
    {
        return store != null && ModelNames().Values.Contains(model.FullName);
    }

    public void Write(string name, string json)
    {
        Store.Write(name, json);
        Forget();
    }

    public void Delete(string name)
    {
        Store.Delete(name);
        Forget();
    }

    // The new name must not be taken, also not with other casing, as a store can ignore that.
    public void Move(string from, string to)
    {
        var json = Store.Read(from) ?? throw new UiDocumentException($"There is no view \"{from}\".");

        if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase) || Store.Read(to) != null)
        {
            throw new UiDocumentException($"There already is a view \"{to}\".");
        }

        Store.Write(to, json);
        Store.Delete(from);
        Forget();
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

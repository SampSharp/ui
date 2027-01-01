namespace SampSharp.Entities.Extensions.UI.Editor;

// Components in files of their own. They are edited as part of the document, and saved to their files.
internal sealed partial class EditorDocument
{
    private readonly UiViewLibrary? _library;

    // The files as they were read or last saved.
    private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);

    // Whether a component can get a file of its own.
    public bool CanShare => _library?.CanCreate == true;

    // The components which have changed since their files were read or saved.
    public IReadOnlyList<string> ChangedFiles =>
    [
        .. _document.Shared
            .Where(x => _files.GetValueOrDefault(x) != ToJson(_document.Components![x]))
            .Order(StringComparer.OrdinalIgnoreCase)
    ];

    public bool IsShared(string? component)
    {
        return component != null && _document.Shared.Contains(component);
    }

    // A component which is in the view file itself.
    public bool IsLocal(string component)
    {
        return _document.Components?.ContainsKey(component) == true && !IsShared(component);
    }

    public void SaveFiles()
    {
        foreach (var name in ChangedFiles)
        {
            var json = ToJson(_document.Components![name]);
            _library!.Write(name, json);
            _files[name] = json;
        }
    }

    // Moves a component of the view into a file, from which other views can use it as well.
    public void Share(string component, string file)
    {
        CheckNewFile(file, component);

        ChangeDocument(document =>
        {
            var shared = document.Components![component];
            CheckShareable(document, shared.Elements);

            document.Components.Remove(component);
            document.Components.Add(file, shared);
            document.Shared.Add(file);

            foreach (var element in document.Elements.Concat(document.Components.Values.SelectMany(x => x.Elements)))
            {
                if (element.Component == component)
                {
                    element.Component = file;
                }
            }
        });
    }

    // A file cannot use the components of a view.
    private static void CheckShareable(UiDocument document, IEnumerable<UiDocumentElement> elements)
    {
        if (elements.Any(x => x.Component != null && !document.Shared.Contains(x.Component)))
        {
            throw new UiDocumentException("It shows another component of this view. Move that one to its own file first.");
        }
    }

    private void CheckNewFile(string file, string? component = null)
    {
        if (!UiViewName.IsValid(file))
        {
            throw new UiDocumentException(
                "A name consists of letters, digits, spaces, \"_\" and \"-\", with \"/\" between the folders.");
        }

        if (_library!.ModelNames().Keys.Contains(file, StringComparer.OrdinalIgnoreCase) ||
            ComponentNames.Any(x => x != component && string.Equals(x, file, StringComparison.OrdinalIgnoreCase)))
        {
            throw new UiDocumentException($"There already is a view or component \"{file}\".");
        }
    }

    private UiDocumentComponent? ReadShared(string name)
    {
        var component = _library?.ReadComponent(name);

        if (component != null)
        {
            _files[name] = ToJson(component);
        }

        return component;
    }

    private static UiDocument Clone(UiDocument document)
    {
        var copy = UiDocument.Parse(ToJson(document));

        foreach (var name in document.Shared)
        {
            (copy.Components ??= []).Add(name, UiDocumentComponent.Parse(ToJson(document.Components![name])));
            copy.Shared.Add(name);
        }

        return copy;
    }

    // The view and the files, to tell whether anything changed.
    private static string State(UiDocument document)
    {
        return ToJson(document) + string.Concat(document.Shared.Order(StringComparer.Ordinal)
            .Select(x => x + ToJson(document.Components![x])));
    }
}

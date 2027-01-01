namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// Keeps views as <c>*.ui.json</c> files in a directory and its subdirectories.
/// </summary>
public sealed class UiFileViewStore : IUiViewStore
{
    private const string Extension = ".ui.json";
    private readonly string _directory;

    /// <summary>
    /// Initializes a new instance of the <see cref="UiFileViewStore" /> class.
    /// </summary>
    /// <param name="directory">The directory of the views. While developing, use the directory in the source of the project.</param>
    public UiFileViewStore(string directory)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);
        _directory = Path.GetFullPath(directory);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetNames()
    {
        if (!Directory.Exists(_directory))
        {
            return [];
        }

        return [.. Directory.EnumerateFiles(_directory, $"*{Extension}", SearchOption.AllDirectories)
            .Select(x => Path.GetRelativePath(_directory, x)[..^Extension.Length].Replace(Path.DirectorySeparatorChar, '/'))
            .Where(UiViewName.IsValid)
            .Order(StringComparer.OrdinalIgnoreCase)];
    }

    /// <inheritdoc />
    public string? Read(string name)
    {
        var path = PathOf(name);
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    /// <inheritdoc />
    public void Write(string name, string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        var path = PathOf(name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
    }

    /// <inheritdoc />
    public void Delete(string name)
    {
        var path = PathOf(name);
        if (!File.Exists(path))
        {
            return;
        }

        File.Delete(path);

        // Up to the directory of the views, which stays.
        for (var folder = Path.GetDirectoryName(path)!;
             folder.Length > _directory.Length && !Directory.EnumerateFileSystemEntries(folder).Any();
             folder = Path.GetDirectoryName(folder)!)
        {
            Directory.Delete(folder);
        }
    }

    private string PathOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return UiViewName.IsValid(name)
            ? Path.Combine(_directory, name + Extension)
            : throw new ArgumentException($"\"{name}\" is not a valid name of a view.", nameof(name));
    }
}

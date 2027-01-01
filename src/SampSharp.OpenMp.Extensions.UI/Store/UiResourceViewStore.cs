using System.Reflection;

namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// Keeps the views which are embedded in an assembly, which can only be read. The logical name of a resource is the path of
/// the view, which a project sets with
/// <c>&lt;EmbeddedResource Include="Views/**/*.ui.json" LogicalName="%(RecursiveDir)%(Filename)%(Extension)" /&gt;</c>.
/// </summary>
public sealed class UiResourceViewStore : IUiViewStore
{
    private const string Extension = ".ui.json";
    private readonly Assembly _assembly;
    private readonly Dictionary<string, string> _resources = new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="UiResourceViewStore" /> class.
    /// </summary>
    /// <param name="assembly">The assembly in which the views are embedded.</param>
    public UiResourceViewStore(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        _assembly = assembly;

        foreach (var resource in assembly.GetManifestResourceNames().Where(x => x.EndsWith(Extension, StringComparison.Ordinal)))
        {
            // On Windows the directories in a logical name are separated by "\".
            var name = resource[..^Extension.Length].Replace('\\', '/');

            if (!UiViewName.IsValid(name))
            {
                throw new InvalidOperationException(
                    $"Resource \"{resource}\" is not named as a view. Give it a LogicalName of \"%(RecursiveDir)%(Filename)%(Extension)\".");
            }

            _resources.Add(name, resource);
        }
    }

    /// <inheritdoc />
    public bool CanWrite => false;

    /// <inheritdoc />
    public IReadOnlyList<string> GetNames()
    {
        return [.. _resources.Keys.Order(StringComparer.OrdinalIgnoreCase)];
    }

    /// <inheritdoc />
    public string? Read(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (!_resources.TryGetValue(name, out var resource))
        {
            return null;
        }

        using var reader = new StreamReader(_assembly.GetManifestResourceStream(resource)!);
        return reader.ReadToEnd();
    }

    /// <inheritdoc />
    public void Write(string name, string json)
    {
        throw new NotSupportedException("Embedded views cannot be changed.");
    }

    /// <inheritdoc />
    public void Delete(string name)
    {
        throw new NotSupportedException("Embedded views cannot be removed.");
    }
}

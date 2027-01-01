using System.Collections.Concurrent;
using System.Reflection;

namespace SampSharp.Entities.Extensions.UI;

// A binding to a property of a component of the player who looks, such as "{Score.Points}".
internal static class UiComponentBinding
{
    private static readonly ConcurrentDictionary<string, Type> _types = new();

    private static readonly MethodInfo _find = typeof(UiViewer).GetMethod(nameof(UiViewer.Find))!;

    public static (PropertyInfo Property, Func<Component?> Component) Parse(string name)
    {
        if (name.Split('.') is not [var typeName, var propertyName])
        {
            throw new UiDocumentException($"\"{name}\" is not a component and a property, such as \"Score.Points\".");
        }

        var type = _types.GetOrAdd(typeName, FindType);
        var property = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);

        return property?.GetMethod?.IsPublic == true
            ? (property, _find.MakeGenericMethod(type).CreateDelegate<Func<Component?>>())
            : throw new UiDocumentException($"'{type.Name}' has no public property '{propertyName}'.");
    }

    private static Type FindType(string name)
    {
        var types = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(TypesOf)
            .Where(x => x.Name == name && !x.ContainsGenericParameters && x.IsAssignableTo(typeof(Component)))
            .ToArray();

        return types switch
        {
            [var type] => type,
            [] => throw new UiDocumentException($"There is no component \"{name}\"."),
            _ => throw new UiDocumentException($"There is more than one component \"{name}\".")
        };
    }

    private static IEnumerable<Type> TypesOf(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            return e.Types.OfType<Type>();
        }
    }
}

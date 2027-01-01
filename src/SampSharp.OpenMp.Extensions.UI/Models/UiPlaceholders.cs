using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;

namespace SampSharp.Entities.Extensions.UI;

// Stands in for the values which a model without sample data does not have, so that its view can be seen while editing.
internal sealed class UiPlaceholders(IServiceProvider services)
{
    // The number of items shown for a list without items.
    public const int ListItems = 3;

    private const int MaxDepth = 3;

    // Null for a type of which no instance can be made, such as an interface.
    public object? Create(Type type)
    {
        return Create(type, 0);
    }

    // The value of a property, or null if the placeholder instance cannot provide it.
    public static object? Read(PropertyInfo property, object model)
    {
        try
        {
            return property.GetValue(model);
        }
        catch (TargetInvocationException)
        {
            return null;
        }
    }

    private object? Create(Type type, int depth)
    {
        if (type.IsAbstract || type.IsInterface || type.ContainsGenericParameters || type.IsArray)
        {
            return null;
        }

        var constructor = type.GetConstructors().OrderBy(x => x.GetParameters().Length).FirstOrDefault();

        if (constructor != null && depth < MaxDepth)
        {
            var arguments = constructor.GetParameters().Select(x => Argument(x.ParameterType, depth + 1)).ToArray();

            try
            {
                return constructor.Invoke(arguments);
            }
            catch (Exception e) when (e is TargetInvocationException or ArgumentException)
            {
                // A constructor which needs real values; do without it.
            }
        }

        return RuntimeHelpers.GetUninitializedObject(type);
    }

    private object? Argument(Type type, int depth)
    {
        if (type == typeof(string))
        {
            return string.Empty;
        }

        if (type.IsValueType)
        {
            return Activator.CreateInstance(type);
        }

        return services.GetService<IServiceProviderIsService>()?.IsService(type) == true
            ? services.GetService(type)
            : Create(type, depth);
    }
}

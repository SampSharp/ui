using System.Reflection;

namespace SampSharp.Entities.Extensions.UI;

// Reads a property through a delegate, which is much cheaper than reflection. Bindings are read on every render.
internal static class UiPropertyGetter
{
    private static readonly MethodInfo _create =
        typeof(UiPropertyGetter).GetMethod(nameof(CreateFor), BindingFlags.NonPublic | BindingFlags.Static)!;

    public static Func<object, object?> Create(PropertyInfo property)
    {
        return (Func<object, object?>)_create.MakeGenericMethod(property.ReflectedType!, property.PropertyType)
            .Invoke(null, [property.GetMethod])!;
    }

    private static Func<object, object?> CreateFor<TTarget, TValue>(MethodInfo get)
    {
        var typed = get.CreateDelegate<Func<TTarget, TValue>>();
        return target => typed((TTarget)target);
    }
}

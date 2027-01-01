namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// A value of an element: either a constant or bound to the model of the view.
/// </summary>
/// <typeparam name="TModel">The type of the model.</typeparam>
/// <typeparam name="TValue">The type of the value.</typeparam>
public readonly struct UiValue<TModel, TValue>
{
    private readonly Func<TModel, TValue>? _binding;
    private readonly TValue _constant;

    private UiValue(Func<TModel, TValue>? binding, TValue constant)
    {
        _binding = binding;
        _constant = constant;
    }

    internal TValue Get(TModel model)
    {
        return _binding == null ? _constant : _binding(model);
    }

    /// <summary>
    /// Creates a constant value.
    /// </summary>
    public static implicit operator UiValue<TModel, TValue>(TValue constant)
    {
        return new UiValue<TModel, TValue>(null, constant);
    }

    /// <summary>
    /// Creates a value which is bound to the model.
    /// </summary>
    public static implicit operator UiValue<TModel, TValue>(Func<TModel, TValue> binding)
    {
        ArgumentNullException.ThrowIfNull(binding);
        return new UiValue<TModel, TValue>(binding, default!);
    }
}

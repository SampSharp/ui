using System.Runtime.CompilerServices;

namespace SampSharp.Entities.SAMP.UI;

/// <summary>
/// Tells shown views that a model changed. A model needs no base class for this, so it can, for example, be a
/// <see cref="Component" />. Models which implement <see cref="System.ComponentModel.INotifyPropertyChanged" /> are
/// followed too.
/// </summary>
/// <remarks>
/// The partial properties of a partial class which is marked with <see cref="UiModelAttribute" /> or
/// <see cref="UiObservableAttribute" /> are implemented by a source generator, which calls
/// <see cref="SetProperty{T}" />.
/// </remarks>
public static class UiModelExtensions
{
    /// <summary>
    /// Sets the backing field of a property and shows the change, if the value changed.
    /// </summary>
    /// <typeparam name="T">The type of the property.</typeparam>
    /// <param name="model">The model.</param>
    /// <param name="field">The backing field.</param>
    /// <param name="value">The new value.</param>
    /// <returns><see langword="true" /> if the value changed.</returns>
    public static bool SetProperty<T>(this object model, ref T field, T value)
    {
        ArgumentNullException.ThrowIfNull(model);

        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        UiChanges.Notify(model);
        return true;
    }

    /// <summary>
    /// Shows the current values of a model in the views which show it, on the next server tick.
    /// </summary>
    /// <param name="model">The model.</param>
    public static void NotifyChanged(this object model)
    {
        ArgumentNullException.ThrowIfNull(model);
        UiChanges.Notify(model);
    }
}

// Who wants to know that a model changed. It does not keep the model alive.
internal static class UiChanges
{
    private static readonly ConditionalWeakTable<object, Subscribers> _models = [];

    public static void Subscribe(object model, Action handler)
    {
        _models.GetValue(model, _ => new Subscribers()).Changed += handler;
    }

    public static void Unsubscribe(object model, Action handler)
    {
        if (_models.TryGetValue(model, out var subscribers))
        {
            subscribers.Changed -= handler;
        }
    }

    public static void Notify(object model)
    {
        if (_models.TryGetValue(model, out var subscribers))
        {
            subscribers.Invoke();
        }
    }

    private sealed class Subscribers
    {
        public event Action? Changed;

        public void Invoke()
        {
            Changed?.Invoke();
        }
    }
}

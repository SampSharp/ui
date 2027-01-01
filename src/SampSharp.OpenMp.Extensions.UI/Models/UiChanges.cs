using System.Runtime.CompilerServices;

namespace SampSharp.Entities.Extensions.UI;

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

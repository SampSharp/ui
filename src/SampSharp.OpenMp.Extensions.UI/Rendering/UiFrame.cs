using System.Numerics;

namespace SampSharp.Entities.Extensions.UI;

// Where an element renders to: its primitives, what clicking each of them does and where the origin of its view is.
internal readonly ref struct UiFrame
{
    private readonly ICollection<object>? _models;

    public UiFrame(Span<UiPrimitive> primitives, Span<Action<UiInstance>?> clicks, Vector2 origin,
        ICollection<object>? models)
    {
        Primitives = primitives;
        Clicks = clicks;
        Origin = origin;
        _models = models;
    }

    public Span<UiPrimitive> Primitives { get; }

    public Span<Action<UiInstance>?> Clicks { get; }

    public Vector2 Origin { get; init; }

    public UiFrame Slice(int start, int length)
    {
        return new UiFrame(Primitives.Slice(start, length), Clicks.Slice(start, length), Origin, _models);
    }

    // The same place, rendered into other buffers, of which the models are still followed.
    public UiFrame Elsewhere(Span<UiPrimitive> primitives, Span<Action<UiInstance>?> clicks)
    {
        return new UiFrame(primitives, clicks, Origin, _models);
    }

    public UiRect Place(UiRect rect)
    {
        return rect with { X = rect.X + Origin.X, Y = rect.Y + Origin.Y };
    }

    // Models of which changes must be shown.
    public void Observe(object model)
    {
        _models?.Add(model);
    }
}

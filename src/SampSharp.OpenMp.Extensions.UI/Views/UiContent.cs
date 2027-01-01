using System.Numerics;

namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// A view with its model, to be shown inside another view.
/// </summary>
/// <remarks>The default value shows nothing.</remarks>
public readonly struct UiContent
{
    private readonly UiRender? _render;
    private readonly Vector2 _position;

    private UiContent(int primitiveCount, UiRender render, Vector2 position)
    {
        PrimitiveCount = primitiveCount;
        _render = render;
        _position = position;
    }

    internal int PrimitiveCount { get; }

    /// <summary>
    /// Creates the content of a view and its model.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <param name="view">The view.</param>
    /// <param name="model">The model which provides the values of the view.</param>
    /// <returns>The content.</returns>
    public static UiContent Of<TModel>(UiView<TModel> view, TModel model) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(model);

        return new UiContent(view.PrimitiveCount, frame =>
        {
            frame.Observe(model);
            view.Render(model, frame);
        }, Vector2.Zero);
    }

    // Primitives which were rendered before.
    internal static UiContent Of(UiPrimitive[] primitives)
    {
        return new UiContent(primitives.Length, frame => primitives.CopyTo(frame.Primitives), Vector2.Zero);
    }

    /// <summary>
    /// Moves the content.
    /// </summary>
    /// <param name="position">The distance from the origin of the containing view.</param>
    /// <returns>The moved content.</returns>
    public UiContent At(Vector2 position)
    {
        return _render == null ? this : new UiContent(PrimitiveCount, _render, _position + position);
    }

    // The frame must hold exactly PrimitiveCount primitives.
    internal void Render(UiFrame frame)
    {
        _render?.Invoke(frame with { Origin = frame.Origin + _position });
    }
}

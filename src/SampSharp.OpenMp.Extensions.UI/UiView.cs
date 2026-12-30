namespace SampSharp.Entities.SAMP.UI;

/// <summary>
/// The definition of a user interface. A view holds no state per player, so a single instance can be shared.
/// </summary>
/// <typeparam name="TModel">The type of the model which provides the values of the view.</typeparam>
public sealed class UiView<TModel> where TModel : class
{
    private readonly UiElement<TModel>[] _elements;

    internal UiView(UiElement<TModel>[] elements)
    {
        _elements = elements;
        PrimitiveCount = elements.Sum(e => e.PrimitiveCount);
    }

    internal int PrimitiveCount { get; }

    internal UiPrimitive[] Render(TModel model)
    {
        var result = new UiPrimitive[PrimitiveCount];
        var offset = 0;

        foreach (var element in _elements)
        {
            element.Render(model, result.AsSpan(offset, element.PrimitiveCount));
            offset += element.PrimitiveCount;
        }

        return result;
    }

    internal Action<UiInstance<TModel>>? GetClickHandler(int primitive)
    {
        var offset = 0;

        foreach (var element in _elements)
        {
            offset += element.PrimitiveCount;

            if (primitive < offset)
            {
                return element.Click;
            }
        }

        return null;
    }
}

/// <summary>
/// Creates views.
/// </summary>
public static class UiView
{
    /// <summary>
    /// Creates a view. Elements are drawn in the order in which they are added.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <param name="configure">Adds the elements to the view.</param>
    /// <returns>The view.</returns>
    public static UiView<TModel> Create<TModel>(Action<UiViewBuilder<TModel>> configure) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(configure);

        var builder = new UiViewBuilder<TModel>();
        configure(builder);
        return builder.Build();
    }

    /// <summary>
    /// Creates a view from the content of a <c>*.ui.json</c> file. Properties and methods of the model which the file refers to
    /// are looked up by name.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <param name="json">The content of the file.</param>
    /// <returns>The view.</returns>
    /// <exception cref="UiDocumentException">The file is invalid or does not match the model.</exception>
    public static UiView<TModel> Parse<TModel>(string json) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(json);

        return UiDocumentLoader<TModel>.Load(UiDocument.Parse(json));
    }
}

namespace SampSharp.Entities.Extensions.UI;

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
    /// Creates a view from the content of a <c>*.ui.json</c> file. Properties of the model which the file refers to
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

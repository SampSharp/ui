namespace SampSharp.Entities.SAMP.UI;

/// <summary>
/// Shows views to players.
/// </summary>
public interface IUiService
{
    /// <summary>
    /// Shows a view to a player. It stays visible until it is closed or the player disconnects.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <param name="player">The player.</param>
    /// <param name="view">The view to show.</param>
    /// <param name="model">The model which provides the values of the view.</param>
    /// <returns>The shown instance of the view.</returns>
    UiInstance<TModel> Show<TModel>(Player player, UiView<TModel> view, TModel model) where TModel : class;

    /// <summary>
    /// Shows the view of the <see cref="IUiViewStore" /> which belongs to the type of the model.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <param name="player">The player.</param>
    /// <param name="model">The model which provides the values of the view.</param>
    /// <returns>The shown instance of the view.</returns>
    /// <exception cref="UiDocumentException">There is no view of the model, more than one, or it is invalid.</exception>
    UiInstance<TModel> Show<TModel>(Player player, TModel model) where TModel : class;

    /// <summary>
    /// Shows a view of the <see cref="IUiViewStore" />.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <param name="player">The player.</param>
    /// <param name="view">The name of the view, such as <c>"shops/main"</c>.</param>
    /// <param name="model">The model which provides the values of the view.</param>
    /// <returns>The shown instance of the view.</returns>
    /// <exception cref="UiDocumentException">There is no such view, it is of another model, or it is invalid.</exception>
    UiInstance<TModel> Show<TModel>(Player player, string view, TModel model) where TModel : class;
}

using System.Globalization;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// Shows views to players.
/// </summary>
public interface IUiService
{
    /// <summary>
    /// Gets or sets the culture with which views are formatted, for players without one of their own. The default is
    /// <see cref="CultureInfo.InvariantCulture" />.
    /// </summary>
    CultureInfo Culture { get; set; }

    /// <summary>
    /// Sets the culture with which views of a player are formatted. Shown views are formatted again.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="culture">The culture, or <see langword="null" /> to use <see cref="Culture" />.</param>
    void SetCulture(Player player, CultureInfo? culture);

    /// <summary>
    /// Gets the culture with which views of a player are formatted: their own, or else <see cref="Culture" />.
    /// </summary>
    /// <param name="player">The player.</param>
    CultureInfo GetCulture(Player player);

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

    /// <summary>
    /// Makes a view with one model for a number of players. Nobody sees it until they are added with
    /// <see cref="UiSharedInstance{TModel}.Add" />.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <param name="view">The view to show.</param>
    /// <param name="model">The model which provides the values of the view.</param>
    /// <returns>The shared view.</returns>
    UiSharedInstance<TModel> CreateShared<TModel>(UiView<TModel> view, TModel model) where TModel : class;

    /// <summary>
    /// Makes a shared view of the view of the <see cref="IUiViewStore" /> which belongs to the type of the model.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <param name="model">The model which provides the values of the view.</param>
    /// <returns>The shared view.</returns>
    /// <exception cref="UiDocumentException">There is no view of the model, more than one, or it is invalid.</exception>
    UiSharedInstance<TModel> CreateShared<TModel>(TModel model) where TModel : class;

    /// <summary>
    /// Makes a shared view of a view of the <see cref="IUiViewStore" />.
    /// </summary>
    /// <typeparam name="TModel">The type of the model.</typeparam>
    /// <param name="view">The name of the view, such as <c>"shops/main"</c>.</param>
    /// <param name="model">The model which provides the values of the view.</param>
    /// <returns>The shared view.</returns>
    /// <exception cref="UiDocumentException">There is no such view, it is of another model, or it is invalid.</exception>
    UiSharedInstance<TModel> CreateShared<TModel>(string view, TModel model) where TModel : class;
}

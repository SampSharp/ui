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
}

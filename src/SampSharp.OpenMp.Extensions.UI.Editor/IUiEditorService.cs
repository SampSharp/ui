namespace SampSharp.Entities.SAMP.UI.Editor;

/// <summary>
/// Lets players edit <c>*.ui.json</c> files in game. The game mode decides which players may do so.
/// </summary>
public interface IUiEditorService
{
    /// <summary>
    /// Opens the editor for a player. If the file does not exist, it is created when saved.
    /// </summary>
    /// <typeparam name="TModel">The type of the model of the view.</typeparam>
    /// <param name="player">The player.</param>
    /// <param name="path">The path of the file to edit. Use the source file rather than the copy in the build output.</param>
    /// <param name="sample">The model which provides the values shown while editing.</param>
    /// <exception cref="InvalidOperationException">The editor is not allowed in this environment.</exception>
    /// <exception cref="UiDocumentException">The file is invalid or does not match the model.</exception>
    void Open<TModel>(Player player, string path, TModel sample) where TModel : class;

    /// <summary>
    /// Closes the editor of a player without saving.
    /// </summary>
    /// <param name="player">The player.</param>
    void Close(Player player);
}

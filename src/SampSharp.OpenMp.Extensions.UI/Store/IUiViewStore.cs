namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// Where the view files are kept. A view has a name such as <c>"shops/main"</c>, in which <c>/</c> separates folders.
/// Register an implementation to keep views elsewhere than in files, such as in a database. Several stores can be
/// registered; a view is read from the first one which has it.
/// </summary>
public interface IUiViewStore
{
    /// <summary>
    /// Gets a value indicating whether views can be written to and removed from this store.
    /// </summary>
    bool CanWrite => true;

    /// <summary>
    /// Gets the names of all views.
    /// </summary>
    IReadOnlyList<string> GetNames();

    /// <summary>
    /// Gets the JSON of a view, or <see langword="null" /> if there is no view with the name.
    /// </summary>
    /// <param name="name">The name of the view.</param>
    string? Read(string name);

    /// <summary>
    /// Creates or replaces a view.
    /// </summary>
    /// <param name="name">The name of the view.</param>
    /// <param name="json">The JSON of the view.</param>
    void Write(string name, string json);

    /// <summary>
    /// Removes a view. A folder without views is gone with its last one.
    /// </summary>
    /// <param name="name">The name of the view.</param>
    void Delete(string name);
}

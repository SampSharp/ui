namespace SampSharp.Entities.Extensions.UI;

/// <summary>
/// Marks a view model, so that view files can be opened and created for it. The view models of the entry assembly are
/// found automatically; add others with <c>AddUiModelsInAssembly</c>. A view model which is a
/// <see cref="Component" /> is shown when it is added to a player, and closed when it is destroyed.
/// </summary>
/// <param name="view">The name of the view to show, which is only needed if there are several views of the model.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class UiModelAttribute(string? view = null) : Attribute
{
    /// <summary>
    /// Gets the name of the view which is shown for a component.
    /// </summary>
    public string? View { get; } = view;

    /// <summary>
    /// Gets or sets a value indicating whether a component is shown when it is added to a player. The default is
    /// <see langword="true" />.
    /// </summary>
    public bool AutoShow { get; set; } = true;
}

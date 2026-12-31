using System.Reflection;
using Microsoft.Extensions.Logging;

namespace SampSharp.Entities.SAMP.UI;

// Shows the view of each view model component of a player, for as long as the component exists.
internal sealed class UiComponentViews(UiService ui, UiViewLibrary views, UiModels models, ILogger<UiComponentViews>? logger = null)
{
    // Added components are shown on the next tick, so that whoever adds one can fill it first.
    private readonly Dictionary<Component, Player> _added = [];
    private readonly Dictionary<Component, UiInstance> _shown = [];

    private static readonly Action<ILogger, string, Exception?> _couldNotShow =
        LoggerMessage.Define<string>(LogLevel.Error, default, "Could not show the view of {Model}.");

    public void Add(Component component, Player player)
    {
        _added[component] = player;
    }

    public void Remove(Component component)
    {
        _added.Remove(component);

        if (_shown.Remove(component, out var instance))
        {
            instance.Close();
        }
    }

    public void Update()
    {
        foreach (var (component, player) in _added.ToArray())
        {
            _added.Remove(component);
            Show(player, component);
        }
    }

    private void Show(Player player, Component component)
    {
        var model = models.Types.FirstOrDefault(x => x.IsInstanceOfType(component));
        var attribute = model?.GetCustomAttribute<UiModelAttribute>();

        if (model == null || attribute is not { AutoShow: true })
        {
            return;
        }

        try
        {
            // A model without views is only used by code.
            if (attribute.View == null && !views.HasViewOf(model))
            {
                return;
            }

            var method = typeof(UiComponentViews).GetMethod(nameof(ShowAs), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(model);

            _shown[component] = (UiInstance)method.Invoke(null, BindingFlags.DoNotWrapExceptions, null,
                [ui, player, attribute.View, component], null)!;
        }
        catch (Exception e)
        {
            // Not thrown, so that the other components are still shown.
            if (logger != null)
            {
                _couldNotShow(logger, model.Name, e);
            }
        }
    }

    private static UiInstance<T> ShowAs<T>(UiService ui, Player player, string? view, Component model) where T : Component
    {
        return view == null ? ui.Show(player, (T)model) : ui.Show(player, view, (T)model);
    }
}

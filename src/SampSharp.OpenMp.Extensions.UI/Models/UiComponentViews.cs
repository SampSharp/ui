using System.Reflection;
using Microsoft.Extensions.Logging;

namespace SampSharp.Entities.SAMP.UI;

// Shows the view of each view model component of a player, for as long as the component exists.
internal sealed class UiComponentViews(
    UiService ui,
    UiViewLibrary views,
    UiModels models,
    IEntityManager entities,
    ILogger<UiComponentViews>? logger = null)
{
    // Components which have been dealt with. The instance is null if there is nothing to show.
    private readonly Dictionary<Component, UiInstance?> _shown = [];
    private Source[]? _sources;

    private static readonly Action<ILogger, string, Exception?> _couldNotShow =
        LoggerMessage.Define<string>(LogLevel.Error, default, "Could not show the view of {Model}.");

    public void Update()
    {
        foreach (var (component, instance) in _shown.Where(x => !x.Key.IsComponentAlive).ToArray())
        {
            instance?.Close();
            _shown.Remove(component);
        }

        foreach (var source in _sources ??= FindSources())
        {
            foreach (var component in source.Components(entities))
            {
                if (component.IsComponentAlive && !_shown.ContainsKey(component) &&
                    entities.GetComponent<Player>(component.Entity) is { } player)
                {
                    _shown[component] = Show(player, component, source);
                }
            }
        }
    }

    private Source[] FindSources()
    {
        return [.. models.Types
            .Where(x => x.IsAssignableTo(typeof(Component)))
            .Select(x => (Type: x, Attribute: x.GetCustomAttribute<UiModelAttribute>()!))
            .Where(x => x.Attribute.AutoShow)
            .Select(x => new Source(x.Type, x.Attribute.View,
                Method(nameof(GetComponents), x.Type).CreateDelegate<Func<IEntityManager, Component[]>>(),
                Method(nameof(ShowAs), x.Type).CreateDelegate<Func<UiService, Player, string?, Component, UiInstance>>()))];
    }

    private UiInstance? Show(Player player, Component component, Source source)
    {
        try
        {
            // A model without views is only used by code.
            if (source.View == null && !views.HasViewOf(source.Model))
            {
                return null;
            }

            return source.Show(ui, player, source.View, component);
        }
        catch (Exception e)
        {
            // Not thrown, as it would be thrown on every tick. It is tried again for the next component.
            if (logger != null)
            {
                _couldNotShow(logger, source.Model.Name, e);
            }

            return null;
        }
    }

    private static MethodInfo Method(string name, Type model)
    {
        return typeof(UiComponentViews).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(model);
    }

    private static Component[] GetComponents<T>(IEntityManager entities) where T : Component
    {
        return entities.GetComponents<T>();
    }

    private static UiInstance<T> ShowAs<T>(UiService ui, Player player, string? view, Component model) where T : Component
    {
        return view == null ? ui.Show(player, (T)model) : ui.Show(player, view, (T)model);
    }

    private sealed record Source(
        Type Model,
        string? View,
        Func<IEntityManager, Component[]> Components,
        Func<UiService, Player, string?, Component, UiInstance> Show);
}

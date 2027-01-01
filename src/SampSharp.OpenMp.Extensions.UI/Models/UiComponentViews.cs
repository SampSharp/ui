using System.Reflection;
using Microsoft.Extensions.Logging;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// Shows the view of each view model component which belongs to a player, for as long as the component exists. The
// component may be on the player or on an entity below the player; the view is a child of that entity.
internal sealed class UiComponentViews(
    UiService ui,
    UiViewLibrary views,
    UiModels models,
    IEntityManager entities,
    ILogger<UiComponentViews>? logger = null)
{
    private static readonly Action<ILogger, string, Exception?> _couldNotShow =
        LoggerMessage.Define<string>(LogLevel.Error, default, "Could not show the view of {Model}.");

    private readonly Dictionary<Type, (Type Model, UiModelAttribute Attribute)?> _attributes = [];

    // The view is shown on the next tick, so that whoever adds the component can fill it first.
    public void Add(Component component)
    {
        if (AttributeOf(component) is not { Attribute.AutoShow: true })
        {
            return;
        }

        // GetComponentInParent does not look at the entity itself.
        var player = entities.GetComponent<Player>(component.Entity) ??
                     entities.GetComponentInParent<Player>(component.Entity);

        if (player == null || ViewsOf(component).Length != 0)
        {
            return;
        }

        var entity = EntityId.NewEntityId();
        entities.AddComponent<UiViewComponent>(entity, component.Entity).Model = component;
        entities.AddComponent<UiPendingViewComponent>(entity).Player = player;
    }

    // Called for every component which is destroyed, so others than view models are ignored right away.
    public void Remove(Component component)
    {
        if (AttributeOf(component) is not { Attribute.AutoShow: true })
        {
            return;
        }

        foreach (var view in ViewsOf(component))
        {
            view.DestroyEntity();
        }
    }

    public void Update()
    {
        foreach (var pending in entities.GetComponents<UiPendingViewComponent>())
        {
            // Showing a view may have destroyed another one.
            if (!pending.IsComponentAlive)
            {
                continue;
            }

            var view = entities.GetComponent<UiViewComponent>(pending.Entity)!;
            pending.Destroy();
            Show(pending.Player, view);
        }
    }

    private UiViewComponent[] ViewsOf(Component model)
    {
        return
        [
            .. entities.GetChildren(model.Entity)
                .Select(entities.GetComponent<UiViewComponent>)
                .OfType<UiViewComponent>()
                .Where(x => ReferenceEquals(x.Model, model))
        ];
    }

    private (Type Model, UiModelAttribute Attribute)? AttributeOf(Component component)
    {
        var type = component.GetType();

        if (!_attributes.TryGetValue(type, out var result))
        {
            var model = models.Types.FirstOrDefault(x => x.IsAssignableFrom(type));
            var attribute = model?.GetCustomAttribute<UiModelAttribute>();

            result = model == null || attribute == null ? null : (model, attribute);
            _attributes[type] = result;
        }

        return result;
    }

    private void Show(Player player, UiViewComponent view)
    {
        var (model, attribute) = AttributeOf(view.Model!)!.Value;

        try
        {
            // A model without views is only used by code.
            if (attribute.View == null && !views.HasViewOf(model))
            {
                view.DestroyEntity();
                return;
            }

            var method = typeof(UiComponentViews).GetMethod(nameof(ShowAs), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(model);

            method.Invoke(this, BindingFlags.DoNotWrapExceptions, null, [player, attribute.View, view], null);
        }
        catch (Exception e)
        {
            view.DestroyEntity();

            // Not thrown, so that the other components are still shown.
            if (logger != null)
            {
                _couldNotShow(logger, model.Name, e);
            }
        }
    }

    private void ShowAs<T>(Player player, string? name, UiViewComponent view) where T : Component
    {
        ui.Show(player, views.Get<T>(name), (T)view.Model!, view);
    }
}

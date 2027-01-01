using System.Collections.Concurrent;
using System.Globalization;

namespace SampSharp.Entities.SAMP.UI;

internal sealed class UiService(IUiSurface surface, IEntityManager entities, UiViewLibrary? views = null) : IUiService
{
    private readonly UiViewLibrary _views = views ?? new UiViewLibrary();
    private readonly ConcurrentQueue<UiInstance> _dirty = new();

    public CultureInfo Culture
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;

            foreach (var view in entities.GetComponents<UiViewComponent>())
            {
                view.Instance?.Redraw();
            }
        }
    } = CultureInfo.InvariantCulture;

    public void SetCulture(Player player, CultureInfo? culture)
    {
        ArgumentNullException.ThrowIfNull(player);

        var component = entities.GetComponent<UiCultureComponent>(player.Entity);

        if (culture == null)
        {
            component?.Destroy();
        }
        else
        {
            component ??= entities.AddComponent<UiCultureComponent>(player.Entity);
            component.Culture = culture;
        }

        foreach (var instance in InstancesOf(player))
        {
            instance.Redraw();
        }
    }

    public CultureInfo GetCulture(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return entities.GetComponent<UiCultureComponent>(player.Entity)?.Culture ?? Culture;
    }

    public UiInstance<TModel> Show<TModel>(Player player, UiView<TModel> view, TModel model) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(model);

        var host = entities.AddComponent<UiViewComponent>(EntityId.NewEntityId(), player.Entity);
        return Show(player, view, model, host);
    }

    // Shows the view in an entity which was already made for it.
    internal UiInstance<TModel> Show<TModel>(Player player, UiView<TModel> view, TModel model, UiViewComponent host)
        where TModel : class
    {
        var entity = host.Entity;
        UiInstance<TModel> instance;

        try
        {
            instance = new UiInstance<TModel>(surface, player, entity, view, model)
            {
                Invalidated = _dirty.Enqueue,
                Closed = _ => entities.Destroy(entity),
                Culture = () => GetCulture(player)
            };
        }
        catch
        {
            entities.Destroy(entity);
            throw;
        }

        host.Instance = instance;

        try
        {
            instance.Open();
        }
        catch
        {
            instance.Close();
            throw;
        }

        return instance;
    }

    public UiInstance<TModel> Show<TModel>(Player player, TModel model) where TModel : class
    {
        return Show(player, _views.Get<TModel>(null), model);
    }

    public UiInstance<TModel> Show<TModel>(Player player, string view, TModel model) where TModel : class
    {
        ArgumentException.ThrowIfNullOrEmpty(view);
        return Show(player, _views.Get<TModel>(view), model);
    }

    public void Flush()
    {
        // Instances which are changed while flushing are handled on the next tick.
        for (var count = _dirty.Count; count > 0 && _dirty.TryDequeue(out var instance); count--)
        {
            instance.Flush();
        }
    }

    public void Click(EntityId element)
    {
        entities.GetComponentInParent<UiViewComponent>(element)?.Instance?.Click(element);
    }

    public void CloseAll(Player player)
    {
        foreach (var instance in InstancesOf(player))
        {
            instance.Close();
        }
    }

    // Not GetComponentsInChildren of the player: the views of model components may be nested deeper than it looks.
    private UiInstance[] InstancesOf(Player player)
    {
        return [.. entities.GetComponents<UiViewComponent>().Select(x => x.Instance).OfType<UiInstance>().Where(x => x.Player == player)];
    }
}

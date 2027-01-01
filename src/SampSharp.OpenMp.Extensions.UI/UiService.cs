using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Logging;

namespace SampSharp.Entities.SAMP.UI;

internal sealed class UiService(IUiSurface surface, IEntityManager entities, UiViewLibrary? views = null,
    ILogger<UiService>? logger = null) : IUiService
{
    private static readonly Action<ILogger, string, Exception?> _warning =
        LoggerMessage.Define<string>(LogLevel.Warning, new EventId(1, "Ui"), "{Message}");

    private readonly UiViewLibrary _views = views ?? new UiViewLibrary();
    private readonly ConcurrentQueue<UiInstance> _dirty = new();
    private readonly List<IUiSharedView> _shared = [];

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

            foreach (var view in _shared)
            {
                view.Redraw();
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

    public UiSharedInstance<TModel> ShowShared<TModel>(UiView<TModel> view, TModel model) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(model);

        var global = new UiGlobalSurface(surface);
        UiSharedInstance<TModel> result = null!;

        result = new UiSharedInstance<TModel>(model, global,
            () => new UiInstance<TModel>(global, null!, default, view, model, part: UiPart.Shared)
            {
                Invalidated = _dirty.Enqueue,
                Culture = () => Culture
            },
            player =>
            {
                var host = entities.AddComponent<UiViewComponent>(EntityId.NewEntityId(), player.Entity);
                return Show(player, view, model, host, result);
            },
            (shared, active) =>
            {
                if (active)
                {
                    _shared.Add(shared);
                }
                else
                {
                    _shared.Remove(shared);
                }
            });

        return result;
    }

    public UiSharedInstance<TModel> ShowShared<TModel>(TModel model) where TModel : class
    {
        return ShowShared(_views.Get<TModel>(null), model);
    }

    public UiSharedInstance<TModel> ShowShared<TModel>(string view, TModel model) where TModel : class
    {
        ArgumentException.ThrowIfNullOrEmpty(view);
        return ShowShared(_views.Get<TModel>(view), model);
    }

    // Shows the view in an entity which was already made for it.
    internal UiInstance<TModel> Show<TModel>(Player player, UiView<TModel> view, TModel model, UiViewComponent host,
        UiSharedInstance<TModel>? shared = null) where TModel : class
    {
        var entity = host.Entity;
        UiInstance<TModel> instance;

        try
        {
            instance = new UiInstance<TModel>(surface, player, entity, view, model,
                shared == null ? UiPart.All : UiPart.Personal)
            {
                Invalidated = _dirty.Enqueue,
                Closed = _ =>
                {
                    entities.Destroy(entity);
                    shared?.Forget(player);
                },
                Culture = () => GetCulture(player),
                Warned = message =>
                {
                    if (logger != null)
                    {
                        _warning(logger, message, null);
                    }
                }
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

    public void ClickShared(Player player, EntityId element)
    {
        foreach (var view in _shared.ToArray())
        {
            if (view.Click(player, element))
            {
                return;
            }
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

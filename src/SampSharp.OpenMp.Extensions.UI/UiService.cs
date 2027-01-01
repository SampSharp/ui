using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Logging;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

internal sealed class UiService(IUiSurface surface, IEntityManager entities, UiViewLibrary? views = null,
    ILogger<UiService>? logger = null) : IUiService
{
    private static readonly Action<ILogger, string, Exception?> _warning =
        LoggerMessage.Define<string>(LogLevel.Warning, new EventId(1, "Ui"), "{Message}");

    private static readonly Action<ILogger, Exception?> _couldNotUpdate =
        LoggerMessage.Define(LogLevel.Error, new EventId(2, "UiUpdate"), "Could not update a view.");

    private readonly UiViewLibrary _views = views ?? new UiViewLibrary();
    private readonly ConcurrentQueue<IUiRenderer> _dirty = new();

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

            foreach (var shared in entities.GetComponents<UiSharedViewComponent>())
            {
                shared.View?.Redraw();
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

    public UiSharedInstance<TModel> CreateShared<TModel>(UiView<TModel> view, TModel model) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(model);

        return new UiSharedInstance<TModel>(this, view, model);
    }

    public UiSharedInstance<TModel> CreateShared<TModel>(TModel model) where TModel : class
    {
        return CreateShared(_views.Get<TModel>(null), model);
    }

    public UiSharedInstance<TModel> CreateShared<TModel>(string view, TModel model) where TModel : class
    {
        ArgumentException.ThrowIfNullOrEmpty(view);
        return CreateShared(_views.Get<TModel>(view), model);
    }

    // The entity of a shared view, while it is on a screen.
    internal UiSharedViewComponent CreateSharedView(IUiSharedView view)
    {
        var component = entities.AddComponent<UiSharedViewComponent>(EntityId.NewEntityId());
        component.View = view;
        return component;
    }

    internal void DestroySharedView(UiSharedViewComponent component)
    {
        if (component.IsComponentAlive)
        {
            entities.Destroy(component.Entity);
        }
    }

    internal UiGlobalCanvas CreateCanvas()
    {
        return new UiGlobalCanvas(surface);
    }

    // The renderer of the part of a shared view which is the same for everyone.
    internal UiRenderer<TModel> CreateRenderer<TModel>(IUiCanvas canvas, EntityId parent, UiView<TModel> view, TModel model)
        where TModel : class
    {
        return new UiRenderer<TModel>(canvas, parent, view, model, UiPart.Shared)
        {
            Invalidated = _dirty.Enqueue,
            Culture = () => Culture
        };
    }

    // The part of a shared view which a player has of their own.
    internal UiInstance<TModel> ShowPersonal<TModel>(Player player, UiView<TModel> view, UiSharedInstance<TModel> shared)
        where TModel : class
    {
        var host = entities.AddComponent<UiViewComponent>(EntityId.NewEntityId(), player.Entity);
        return Show(player, view, shared.Model, host, shared);
    }

    // Shows the view in an entity which was already made for it.
    internal UiInstance<TModel> Show<TModel>(Player player, UiView<TModel> view, TModel model, UiViewComponent host,
        UiSharedInstance<TModel>? shared = null) where TModel : class
    {
        var entity = host.Entity;
        var instance = new UiInstance<TModel>(surface, player, entity, view, model,
            shared == null ? UiPart.All : UiPart.Personal)
        {
            Invalidated = _dirty.Enqueue,
            Detach = () =>
            {
                entities.Destroy(entity);
                shared?.Forget(player);
            },
            Culture = () => GetCulture(player),
            Needed = shared == null ? null : () => shared.HasPersonal,
            Warned = message =>
            {
                if (logger != null)
                {
                    _warning(logger, message, null);
                }
            }
        };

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
        for (var count = _dirty.Count; count > 0 && _dirty.TryDequeue(out var renderer); count--)
        {
            try
            {
                renderer.Flush();
            }
            // Not thrown, so that the other views are still updated.
            catch (Exception e)
            {
                if (logger != null)
                {
                    _couldNotUpdate(logger, e);
                }
            }
        }
    }

    public void ClickShared(Player player, EntityId element)
    {
        foreach (var shared in entities.GetComponents<UiSharedViewComponent>())
        {
            if (shared.View?.Click(player, element) == true)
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

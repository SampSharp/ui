using System.Collections.Concurrent;
using System.Globalization;

namespace SampSharp.Entities.SAMP.UI;

internal sealed class UiService(IUiSurface surface, UiViewLibrary? views = null) : IUiService
{
    private readonly UiViewLibrary _views = views ?? new UiViewLibrary();
    private readonly List<UiInstance> _instances = [];
    private readonly Dictionary<EntityId, UiInstance> _elements = [];
    private readonly ConcurrentQueue<UiInstance> _dirty = new();
    private readonly Dictionary<Player, CultureInfo> _cultures = [];

    public CultureInfo Culture
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;

            foreach (var instance in _instances)
            {
                instance.Redraw();
            }
        }
    } = CultureInfo.InvariantCulture;

    public void SetCulture(Player player, CultureInfo? culture)
    {
        ArgumentNullException.ThrowIfNull(player);

        if (culture == null)
        {
            _cultures.Remove(player);
        }
        else
        {
            _cultures[player] = culture;
        }

        foreach (var instance in _instances.Where(x => x.Player == player))
        {
            instance.Redraw();
        }
    }

    public CultureInfo GetCulture(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return _cultures.GetValueOrDefault(player) ?? Culture;
    }

    // Forgets a player who left.
    public void Remove(Player player)
    {
        CloseAll(player);
        _cultures.Remove(player);
    }

    public UiInstance<TModel> Show<TModel>(Player player, UiView<TModel> view, TModel model) where TModel : class
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(model);

        var instance = new UiInstance<TModel>(surface, player, view, model)
        {
            Invalidated = _dirty.Enqueue,
            Closed = Remove,
            Culture = () => GetCulture(player)
        };

        _instances.Add(instance);

        foreach (var element in instance.Elements)
        {
            _elements[element] = instance;
        }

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
        if (_elements.TryGetValue(element, out var instance))
        {
            instance.Click(element);
        }
    }

    public void CloseAll(Player player)
    {
        foreach (var instance in _instances.Where(x => x.Player == player).ToArray())
        {
            instance.Close();
        }
    }

    private void Remove(UiInstance instance)
    {
        _instances.Remove(instance);

        foreach (var element in instance.Elements)
        {
            _elements.Remove(element);
        }
    }
}

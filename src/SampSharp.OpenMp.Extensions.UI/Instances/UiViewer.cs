using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// The player for whom a view is being rendered, whose components bindings such as "{Score.Points}" read.
internal readonly ref struct UiViewer
{
    [ThreadStatic] private static Player? _player;
    [ThreadStatic] private static ICollection<object>? _observed;

    private readonly Player? _previousPlayer;
    private readonly ICollection<object>? _previousObserved;

    public UiViewer(Player? player, ICollection<object> observed)
    {
        _previousPlayer = _player;
        _previousObserved = _observed;
        _player = player;
        _observed = observed;
    }

    // The component of the player, of which changes are shown, or null if there is none.
    public static Component? Find<TComponent>() where TComponent : Component
    {
        var component = _player == null ? null : _player as TComponent ?? _player.GetComponent<TComponent>();

        if (component != null)
        {
            _observed?.Add(component);
        }

        return component;
    }

    public void Dispose()
    {
        _player = _previousPlayer;
        _observed = _previousObserved;
    }
}

using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// The global text draws of one shared view, which are shown to its players.
internal sealed class UiGlobalCanvas(IUiSurface surface) : IUiCanvas
{
    private readonly List<Player> _players = [];
    private readonly List<Handle> _handles = [];

    public IUiHandle? TryCreate(EntityId parent, int above)
    {
        var blank = new UiPrimitive { Text = "_" };

        if (surface.TryCreateShared(blank, parent, above) is not { } textDraw)
        {
            return null;
        }

        var handle = new Handle(this, textDraw);
        _handles.Add(handle);
        return handle;
    }

    public void Add(Player player)
    {
        _players.Add(player);

        foreach (var handle in _handles)
        {
            handle.TextDraw.Show(player);
        }
    }

    public void Remove(Player player)
    {
        if (!_players.Remove(player) || !player.IsComponentAlive)
        {
            return;
        }

        foreach (var handle in _handles)
        {
            handle.TextDraw.Hide(player);
        }
    }

    private sealed class Handle(UiGlobalCanvas owner, IUiSharedTextDraw textDraw) : IUiHandle
    {
        public IUiSharedTextDraw TextDraw { get; } = textDraw;

        public EntityId Id => TextDraw.Id;

        public int Order => TextDraw.Order;

        public void Apply(in UiPrimitive state, UiPrimitive? previous)
        {
            if (!TextDraw.Apply(state, previous))
            {
                return;
            }

            foreach (var player in owner._players)
            {
                TextDraw.Show(player);
            }
        }

        public void Destroy()
        {
            owner._handles.Remove(this);
            TextDraw.Destroy();
        }
    }
}

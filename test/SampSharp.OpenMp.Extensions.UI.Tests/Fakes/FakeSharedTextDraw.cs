namespace SampSharp.Entities.SAMP.UI.Tests;

internal sealed class FakeSharedTextDraw(UiPrimitive state, int order) : IUiSharedTextDraw
{
    public EntityId Id { get; } = EntityId.NewEntityId();

    public int Order { get; } = order;

    public string Text { get; private set; } = state.Text;

    public List<Player> Viewers { get; } = [];

    public bool Destroyed { get; private set; }

    public void Apply(in UiPrimitive next)
    {
        Text = next.Text;
    }

    public void Show(Player player)
    {
        if (!Viewers.Any(x => ReferenceEquals(x, player)))
        {
            Viewers.Add(player);
        }
    }

    public void Hide(Player player)
    {
        Viewers.Remove(player);
    }

    public void Destroy()
    {
        Destroyed = true;
    }
}

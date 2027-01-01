using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Tests;

internal sealed class FakeSharedTextDraw(UiPrimitive state, int order) : IUiSharedTextDraw
{
    public EntityId Id { get; } = EntityId.NewEntityId();

    public int Order { get; } = order;

    public string Text { get; private set; } = state.Text;

    public List<Player> Viewers { get; } = [];

    public bool Destroyed { get; private set; }

    public EntityId Parent { get; init; }

    public bool Apply(in UiPrimitive next, UiPrimitive? previous)
    {
        Text = next.Text;
        return previous is not { } old || old with { Text = next.Text } != next;
    }

    public int Shows { get; private set; }

    public void Show(Player player)
    {
        Shows++;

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

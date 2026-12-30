using System.Numerics;

namespace SampSharp.Entities.SAMP.UI;

internal sealed class TextDrawSurface(IWorldService worldService) : IUiSurface
{
    public IReadOnlyList<IUiHandle> Create(Player player, int count)
    {
        var textDraws = new List<PlayerTextDraw>(count);

        try
        {
            for (var i = 0; i < count; i++)
            {
                textDraws.Add(worldService.CreatePlayerTextDraw(player, Vector2.Zero, "_", player.Entity));
            }
        }
        catch
        {
            foreach (var textDraw in textDraws)
            {
                textDraw.DestroyEntity();
            }

            throw;
        }

        // Clients draw text draws in order of their ID, and freed IDs are reused.
        textDraws.Sort((a, b) => a.Id.CompareTo(b.Id));

        return textDraws.ConvertAll(x => (IUiHandle)new Handle(x));
    }

    private sealed class Handle(PlayerTextDraw textDraw) : IUiHandle
    {
        public EntityId Id { get; } = textDraw.Entity;

        public void Apply(in UiPrimitive state, UiPrimitive? previous)
        {
            if (!textDraw.IsComponentAlive)
            {
                return;
            }

            if (!state.Visible)
            {
                if (previous is { Visible: true })
                {
                    textDraw.Hide();
                }

                return;
            }

            // Changing the text is sent to the client directly, other changes require showing the text draw again.
            if (previous is { Visible: true } old && old with { Text = state.Text } == state)
            {
                textDraw.Text = state.Text;
                return;
            }

            textDraw.Position = state.Position;
            textDraw.Font = state.Font;
            textDraw.Text = state.Text;
            textDraw.LetterSize = state.LetterSize;
            textDraw.TextSize = state.TextSize;
            textDraw.Alignment = state.Alignment;
            textDraw.ForeColor = state.Color;
            textDraw.Outline = state.Outline;
            textDraw.Shadow = state.Shadow;
            textDraw.Selectable = state.Selectable;
            textDraw.Show();
        }

        public void Destroy()
        {
            if (textDraw.IsComponentAlive)
            {
                textDraw.DestroyEntity();
            }
        }
    }
}

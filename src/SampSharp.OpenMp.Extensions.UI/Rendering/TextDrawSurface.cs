using System.Numerics;
using SampSharp.OpenMp.Core.Api;

namespace SampSharp.Entities.SAMP.UI;

internal sealed class TextDrawSurface(IWorldService worldService) : IUiSurface
{
    // The size of the pool of player text draws of open.mp.
    private const int PoolSize = 256;

    public IUiHandle? TryCreate(Player player, EntityId parent, int above)
    {
        if (!Taken(player).Skip(above + 1).Contains(false))
        {
            return null;
        }

        // The server gives out the lowest free ID, so the ones below are held until one above is reached.
        var below = new List<PlayerTextDraw>();

        try
        {
            while (true)
            {
                var textDraw = worldService.CreatePlayerTextDraw(player, Vector2.Zero, "_", parent);

                if (textDraw.Id > above)
                {
                    return new Handle(textDraw);
                }

                below.Add(textDraw);
            }
        }
        finally
        {
            foreach (var textDraw in below)
            {
                textDraw.DestroyEntity();
            }
        }
    }

    public IUiSharedTextDraw? TryCreateShared(in UiPrimitive state, int above)
    {
        // As with player text draws, the lower IDs are held until one above is reached.
        var below = new List<TextDraw>();

        try
        {
            while (true)
            {
                var textDraw = worldService.CreateTextDraw(state.Position, state.Text);

                if (textDraw.Id > above)
                {
                    var shared = new Shared(textDraw);
                    shared.Apply(state);
                    return shared;
                }

                below.Add(textDraw);
            }
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        finally
        {
            foreach (var textDraw in below)
            {
                textDraw.DestroyEntity();
            }
        }
    }

    public int Free(Player player)
    {
        return Taken(player).Count(x => !x);
    }

    // Whether each ID of the player is in use. Checked up front, as creating a text draw in a full pool fails.
    private static bool[] Taken(Player player)
    {
        IPlayer native = player;

        if (!native.TryQueryExtension<IPlayerTextDrawData>(out var data))
        {
            throw new InvalidOperationException("Missing text draw data");
        }

        var pool = data.AsPool();
        var taken = new bool[PoolSize];

        for (var id = 0; id < PoolSize; id++)
        {
            taken[id] = pool.Get(id).HasValue;
        }

        return taken;
    }

    private sealed class Shared(TextDraw textDraw) : IUiSharedTextDraw
    {
        private readonly bool _proportional = textDraw.Proportional;

        public void Apply(in UiPrimitive state)
        {
            if (!textDraw.IsComponentAlive)
            {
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
            textDraw.UseBox = state.BoxColor != null;

            if (state.BoxColor is { } boxColor)
            {
                textDraw.BoxColor = boxColor;
            }

            textDraw.Selectable = state.Selectable;
            textDraw.Proportional = state.Proportional ?? _proportional;

            if (state.Font == TextDrawFont.PreviewModel)
            {
                textDraw.PreviewModel = state.Model;
                textDraw.BackColor = state.BackColor;
                textDraw.SetPreviewRotation(state.Rotation, state.Zoom);

                if (state.VehicleColors is var (first, second))
                {
                    textDraw.SetPreviewVehicleColor(first, second);
                }
            }
            else
            {
                textDraw.BackColor = state.OutlineColor ?? Color.Black;
            }
        }

        public EntityId Id { get; } = textDraw.Entity;

        public int Order { get; } = textDraw.Id;

        public void Show(Player player)
        {
            if (textDraw.IsComponentAlive)
            {
                textDraw.Show(player);
            }
        }

        public void Hide(Player player)
        {
            if (textDraw.IsComponentAlive)
            {
                textDraw.Hide(player);
            }
        }

        public void Destroy()
        {
            if (textDraw.IsComponentAlive)
            {
                textDraw.DestroyEntity();
            }
        }
    }

    private sealed class Handle(PlayerTextDraw textDraw) : IUiHandle
    {
        private readonly bool _proportional = textDraw.Proportional;

        public EntityId Id { get; } = textDraw.Entity;

        public int Order { get; } = textDraw.Id;

        public void Apply(in UiPrimitive state, UiPrimitive? previous)
        {
            if (!textDraw.IsComponentAlive)
            {
                return;
            }

            // Changing the text is sent to the client directly, other changes require showing the text draw again.
            if (previous is { } old && old with { Text = state.Text } == state)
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
            textDraw.UseBox = state.BoxColor != null;

            if (state.BoxColor is { } boxColor)
            {
                textDraw.BoxColor = boxColor;
            }

            textDraw.Selectable = state.Selectable;
            textDraw.Proportional = state.Proportional ?? _proportional;

            if (state.Font == TextDrawFont.PreviewModel)
            {
                textDraw.PreviewModel = state.Model;
                textDraw.BackColor = state.BackColor;
                textDraw.SetPreviewRotation(state.Rotation, state.Zoom);

                if (state.VehicleColors is var (first, second))
                {
                    textDraw.SetPreviewVehicleColor(first, second);
                }
            }
            else if (state.OutlineColor != null || previous?.OutlineColor != null || previous?.Font == TextDrawFont.PreviewModel)
            {
                // The back color of a preview is its background; for text it is the color of the outline and shadow.
                textDraw.BackColor = state.OutlineColor ?? Color.Black;
            }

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

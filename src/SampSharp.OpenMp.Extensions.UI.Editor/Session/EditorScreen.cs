using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

// What a player sees of the editor: the edited view, with the toolbar or a panel on top of it.
internal sealed class EditorScreen(IUiSurface surface, Player player, EntityId parent)
{
    private readonly Layers _layers = new();
    private UiInstance<Layers>? _instance;
    private (int Preview, int Overlay) _size;

    public void Show(UiPrimitive[] preview, UiContent overlay)
    {
        // The overlay is what the player works with, so the preview is what gives up text draws.
        // Other views of the player and the game mode may hold text draws too.
        var available = surface.Free(player) + (_instance?.TextDraws ?? 0) - overlay.PrimitiveCount -
                        UiBoxFlush.After(preview).Count();
        _layers.Preview = UiContent.Of(preview[..Fitting(preview, available)]);
        _layers.Overlay = overlay;
        var size = (_layers.Preview.PrimitiveCount, _layers.Overlay.PrimitiveCount);

        if (_instance == null || size != _size)
        {
            // New text draws, as the drawing order depends on their IDs.
            Destroy();
            _size = size;
            var view = UiView.Create<Layers>(ui => ui
                .Slot(size.Item1, x => x.Preview, interactive: false)
                .Slot(size.Item2, x => x.Overlay));
            _instance = new UiInstance<Layers>(surface, player, parent, view, _layers);
        }

        _instance.Refresh();
    }

    // The number of elements from the start which fit. Hidden ones take no text draw.
    private static int Fitting(UiPrimitive[] preview, int available)
    {
        var length = 0;

        while (length < preview.Length && (!preview[length].Visible || available-- > 0))
        {
            length++;
        }

        return length;
    }

    public void Click(EntityId element)
    {
        _instance?.Click(element);
    }

    public void Destroy()
    {
        _instance?.Close();
        _instance = null;
    }

    private sealed class Layers
    {
        public UiContent Preview { get; set; }
        public UiContent Overlay { get; set; }
    }
}

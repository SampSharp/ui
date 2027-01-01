using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI;

// Marks the view of a model component which still has to be shown.
internal sealed class UiPendingViewComponent : Component
{
    public Player Player { get; set; } = null!;
}

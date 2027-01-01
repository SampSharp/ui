namespace SampSharp.Entities.Extensions.UI;

// A shared view which is on a screen. Its entity is the parent of the global text draws of the view.
internal sealed class UiSharedViewComponent : Component
{
    public IUiSharedView? View { get; set; }

    protected override void OnDestroyComponent()
    {
        View?.Discard();
    }
}

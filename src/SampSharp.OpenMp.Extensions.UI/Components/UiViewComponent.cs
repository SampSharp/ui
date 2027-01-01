namespace SampSharp.Entities.Extensions.UI;

// A view which is shown to a player. Its entity is the parent of the text draws of the view, and is a child of the player
// or, for the view of a model component, of the entity of that component.
internal sealed class UiViewComponent : Component
{
    public UiInstance? Instance { get; set; }

    // The model component whose view this is, if it is shown because of that component.
    public Component? Model { get; set; }

    protected override void OnDestroyComponent()
    {
        Instance?.Close();
    }
}

namespace SampSharp.Entities.Extensions.UI.Editor;

// The editor of a player. Its entity is a child of the player and the parent of the text draws of the editor.
internal sealed class EditorSessionComponent : Component
{
    public EditorSession? Session { get; set; }

    protected override void OnDestroyComponent()
    {
        Session?.Discard();
    }
}

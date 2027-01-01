namespace SampSharp.Entities.Extensions.UI.Editor;

// What is being edited: how it is called, how it is saved (null if it is read-only) and what happens after the player closes
// the editor.
internal sealed record EditorFile(string Name, Action<string>? Write, Action? Closed = null);

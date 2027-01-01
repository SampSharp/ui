namespace SampSharp.Entities.Extensions.UI.Editor;

internal enum EditorMode
{
    // The player clicks with the mouse.
    Cursor,

    // The player is frozen and moves the selected element with the movement keys.
    Adjust,

    Dialog,
    ColorPicker,
    AssetPicker,
    Rotator,
    Mover,
    Closed
}

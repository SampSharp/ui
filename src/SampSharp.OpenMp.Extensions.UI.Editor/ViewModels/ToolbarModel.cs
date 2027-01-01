namespace SampSharp.Entities.Extensions.UI.Editor;

// The buttons are grouped by what they work on: the selection, the elements, the history and the file.
internal sealed record ToolbarModel(
    ButtonModel Previous,
    ButtonModel Next,
    string Selection,
    IReadOnlyList<ButtonModel> Actions,
    ButtonModel Delete,
    IReadOnlyList<ButtonModel> History,
    string View,
    IReadOnlyList<ButtonModel> File,
    string Help);

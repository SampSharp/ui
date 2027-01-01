using System.Numerics;

namespace SampSharp.Entities.Extensions.UI.Editor;

internal sealed record AssetPickerModel(
    string Title,
    IReadOnlyList<CellModel> Cells,
    ButtonModel Previous,
    ButtonModel Next,
    ButtonModel Search,
    ButtonModel Back,
    ButtonModel Confirm);

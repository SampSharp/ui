using System.Numerics;

namespace SampSharp.Entities.SAMP.UI.Editor;

internal sealed record ColorPickerModel(
    string Title,
    Color Previous,
    bool ShowPrevious,
    IReadOnlyList<SwatchModel> Palette,
    IReadOnlyList<SwatchModel> Recent,
    IReadOnlyList<ButtonModel> Buttons);

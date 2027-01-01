using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

internal sealed record ColorPickerModel(
    string Title,
    Color Previous,
    bool ShowPrevious,
    IReadOnlyList<SwatchModel> Palette,
    IReadOnlyList<SwatchModel> Recent,
    IReadOnlyList<ButtonModel> Buttons);

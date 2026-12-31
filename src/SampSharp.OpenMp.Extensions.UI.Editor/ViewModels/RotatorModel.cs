using System.Numerics;

namespace SampSharp.Entities.SAMP.UI.Editor;

internal sealed record RotatorModel(
    IReadOnlyList<RotatorRowModel> Rows,
    ButtonModel Step,
    ButtonModel Custom,
    ButtonModel Back,
    ButtonModel Confirm);

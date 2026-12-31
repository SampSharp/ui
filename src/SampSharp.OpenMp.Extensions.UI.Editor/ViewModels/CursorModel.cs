using System.Numerics;

namespace SampSharp.Entities.SAMP.UI.Editor;

internal sealed record CursorModel(
    IReadOnlyList<AreaModel> Areas,
    OutlineModel Selection,
    OutlineModel Cell,
    ToolbarModel Toolbar,
    float ToolbarTop);

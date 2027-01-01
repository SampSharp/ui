using System.Numerics;

namespace SampSharp.Entities.Extensions.UI.Editor;

internal sealed record CursorModel(
    IReadOnlyList<AreaModel> Areas,
    OutlineModel Selection,
    OutlineModel Cell,
    ToolbarModel Toolbar,
    float ToolbarTop);

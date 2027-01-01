using System.Numerics;

namespace SampSharp.Entities.Extensions.UI.Editor;

internal sealed record MoverModel(OutlineModel Selection, OutlineModel Cell, MoverPanelModel Panel, Vector2 PanelPosition);

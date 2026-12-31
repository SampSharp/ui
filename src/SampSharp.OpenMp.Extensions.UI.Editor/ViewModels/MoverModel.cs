using System.Numerics;

namespace SampSharp.Entities.SAMP.UI.Editor;

internal sealed record MoverModel(OutlineModel Selection, OutlineModel Cell, MoverPanelModel Panel, Vector2 PanelPosition);

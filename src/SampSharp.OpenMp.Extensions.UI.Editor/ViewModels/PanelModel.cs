using System.Numerics;

namespace SampSharp.Entities.SAMP.UI.Editor;

internal sealed record PanelModel<T>(T Content, Vector2 Position) where T : class;

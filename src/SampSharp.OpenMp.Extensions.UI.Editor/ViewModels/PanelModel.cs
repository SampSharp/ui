using System.Numerics;

namespace SampSharp.Entities.Extensions.UI.Editor;

internal sealed record PanelModel<T>(T Content, Vector2 Position) where T : class;

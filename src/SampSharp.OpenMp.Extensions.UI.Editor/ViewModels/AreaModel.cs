using System.Numerics;
using SampSharp.Entities.SAMP;

namespace SampSharp.Entities.Extensions.UI.Editor;

// A rectangle which can be clicked: an area of an element.
internal sealed record AreaModel(UiRect Rect, Color Color, Action? Click);

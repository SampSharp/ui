using System.Numerics;

namespace SampSharp.Entities.SAMP.UI.Editor;

// A color which can be picked, marked if it is the picked one.
internal sealed record SwatchModel(Color Color, bool Marked, Action? Click);
